using Open.IdentityServer;
using Open.IdentityServer.Models;
using Open.IdentityServer.Services;
using Open.IdentityServer.Stores;
using Open.IdentityServer.Stores.Serialization;

namespace IdentityApi.Oidc;

/// <summary>
/// Authorization code store that atomically consumes each code in PostgreSQL on first redemption
/// and ends the session if a consumed code is replayed concurrently or sequentially.
/// </summary>
public sealed class AtomicAuthorizationCodeStore(
    PersistedGrantStore grantStore,
    IPersistentGrantSerializer serializer,
    IHandleGenerationService handleGenerationService,
    ITelemetryService telemetryService,
    ILogger<DefaultAuthorizationCodeStore> logger,
    IdentitySessions sessions,
    TimeProvider timeProvider) : IAuthorizationCodeStore
{
    private const string GrantType = IdentityServerConstants.PersistedGrantTypes.AuthorizationCode;
    private readonly DefaultAuthorizationCodeStore inner =
        new(grantStore, serializer, handleGenerationService, telemetryService, logger);

    public Task<string> StoreAuthorizationCodeAsync(AuthorizationCode code) =>
        inner.StoreAuthorizationCodeAsync(code);

    public async Task<AuthorizationCode?> GetAuthorizationCodeAsync(string code)
    {
        using var activity = telemetryService.Trace("Open.IdentityServer.Stores", nameof(GetAuthorizationCodeAsync));
        var hashedKey = PersistedGrantStore.HashGrantKey(code, GrantType);
        var result = await grantStore.TryConsumeGrantAsync(hashedKey, GrantType, timeProvider.GetUtcNow().UtcDateTime);

        if (result.AlreadyConsumed)
        {
            logger.LogWarning("Authorization code was already consumed; ending its session.");
            await sessions.EndAsync(result.Grant?.SessionId, "authorization code reuse");
            return null;
        }

        if (result.Grant is null)
        {
            logger.LogDebug("{GrantType} grant not found in store.", GrantType);
            return null;
        }

        try
        {
            return serializer.Deserialize<AuthorizationCode>(result.Grant.Data);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to deserialize JSON from grant store.");
            return null;
        }
    }

    public Task RemoveAuthorizationCodeAsync(string code)
    {
        // GetAuthorizationCodeAsync already marks the grant consumed; keeping the short-lived
        // consumed row until expiration allows sequential replay attempts to revoke the session.
        return Task.CompletedTask;
    }
}
