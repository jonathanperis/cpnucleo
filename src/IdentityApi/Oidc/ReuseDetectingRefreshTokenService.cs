using System.Runtime.CompilerServices;
using Open.IdentityServer;
using Open.IdentityServer.Models;
using Open.IdentityServer.Services;
using Open.IdentityServer.Stores;
using Open.IdentityServer.Validation;

namespace IdentityApi.Oidc;

/// <summary>
/// One-time refresh tokens with atomic reuse detection. Presenting a refresh token that was already
/// exchanged—including concurrently—ends the entire session: its refresh tokens are revoked and API
/// hosts stop accepting its access tokens.
/// </summary>
public sealed class ReuseDetectingRefreshTokenService(
    IRefreshTokenStore refreshTokenStore,
    PersistedGrantStore persistedGrantStore,
    IProfileService profile,
    TimeProvider clock,
    ITelemetryService telemetry,
    ILogger<DefaultRefreshTokenService> logger,
    IdentitySessions sessions)
    : DefaultRefreshTokenService(refreshTokenStore, profile, clock, telemetry, logger)
{
    private sealed record ClaimedHandle(string Handle);

    private static readonly ConditionalWeakTable<RefreshToken, ClaimedHandle> ClaimedTokens = new();

    public override async Task<TokenValidationResult> ValidateRefreshTokenAsync(string tokenHandle, Client client)
    {
        var result = await base.ValidateRefreshTokenAsync(tokenHandle, client);
        if (result.IsError || result.RefreshToken is null || client.RefreshTokenUsage != TokenUsage.OneTimeOnly)
            return result;

        var claimed = await persistedGrantStore.TryConsumeAsync(
            HashRefreshTokenKey(tokenHandle),
            Clock.GetUtcNow().UtcDateTime);

        if (!claimed)
        {
            Logger.LogWarning("Concurrent reuse of a refresh token detected during validation; ending its session.");
            await sessions.EndAsync(result.RefreshToken.SessionId, "refresh token reuse");
            return new TokenValidationResult
            {
                IsError = true,
                Error = OidcConstants.TokenErrors.InvalidGrant
            };
        }

        lock (ClaimedTokens)
        {
            ClaimedTokens.AddOrUpdate(result.RefreshToken, new ClaimedHandle(tokenHandle));
        }

        return result;
    }

    public override async Task<string> UpdateRefreshTokenAsync(string handle, RefreshToken refreshToken, Client client)
    {
        if (client.RefreshTokenUsage == TokenUsage.OneTimeOnly)
        {
            bool claimedDuringValidation;
            lock (ClaimedTokens)
            {
                claimedDuringValidation = ClaimedTokens.TryGetValue(refreshToken, out var claimed) &&
                    string.Equals(claimed.Handle, handle, StringComparison.Ordinal) &&
                    ClaimedTokens.Remove(refreshToken);
            }

            if (!claimedDuringValidation)
            {
                var claimed = await persistedGrantStore.TryConsumeAsync(
                    HashRefreshTokenKey(handle),
                    Clock.GetUtcNow().UtcDateTime);

                if (!claimed)
                {
                    Logger.LogWarning("Concurrent reuse of a refresh token detected during update; ending its session.");
                    await sessions.EndAsync(refreshToken.SessionId, "refresh token reuse");
                    throw new InvalidOperationException("The refresh token has already been consumed.");
                }
            }
        }

        return await base.UpdateRefreshTokenAsync(handle, refreshToken, client);
    }

    protected override async Task<bool> AcceptConsumedTokenAsync(RefreshToken refreshToken)
    {
        Logger.LogWarning("A consumed refresh token was presented again; ending its session.");
        await sessions.EndAsync(refreshToken.SessionId, "refresh token reuse");
        return false;
    }

    private static string HashRefreshTokenKey(string handle) =>
        PersistedGrantStore.HashGrantKey(handle, IdentityServerConstants.PersistedGrantTypes.RefreshToken);
}
