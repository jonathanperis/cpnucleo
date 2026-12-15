using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Security;

/// <summary>
/// Confirms that a validated JWT still describes a live session: the account is active, its
/// credentials have not changed since the token was issued (security stamp), an admin claim is
/// still backed by configuration, and the sign-in session (<c>sid</c>) has not been ended by a
/// sign-out or refresh token reuse. Service-client tokens carry no <c>sid</c>. Results are cached briefly so revocation takes effect within
/// <see cref="CacheDuration"/> (<c>Auth:SessionValidationCacheSeconds</c>, 30 by default) without a
/// database round trip per request.
/// </summary>
public sealed class TokenSessionValidator(
    NpgsqlDataSource dataSource,
    IConfiguration configuration,
    IMemoryCache cache,
    TimeProvider? timeProvider = null)
{
    public const int DefaultCacheSeconds = 30;
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public TimeSpan CacheDuration { get; } = TimeSpan.FromSeconds(
        configuration.GetValue("Auth:SessionValidationCacheSeconds", DefaultCacheSeconds));

    /// <summary>Checks that <paramref name="principal"/>'s session is still live.</summary>
    /// <returns>Null when the session is valid, otherwise the reason it is not.</returns>
    public Task<string?> ValidateAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default) =>
        ValidateAsync(principal, bypassCache: false, cancellationToken);

    /// <summary>
    /// Checks that <paramref name="principal"/>'s session is still live, optionally bypassing the cache
    /// (for example on periodic SSE convergence ticks or when <see cref="CacheDuration"/> is zero).
    /// </summary>
    public async Task<string?> ValidateAsync(ClaimsPrincipal principal, bool bypassCache, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(principal.FindFirst(CpnucleoClaimTypes.Subject)?.Value, out var userId))
            return "The token has no valid subject.";

        var stamp = principal.FindFirst(CpnucleoClaimTypes.SecurityStamp)?.Value;
        if (string.IsNullOrWhiteSpace(stamp))
            return "The token was issued before session validation; sign in again.";

        var useCache = !bypassCache && CacheDuration > TimeSpan.Zero;
        var sessionId = principal.FindFirst(SessionIdClaimType)?.Value is { Length: > 0 } sid ? sid : null;
        var now = _timeProvider.GetUtcNow();

        SessionAccount? account = null;
        var sessionLive = false;
        var hasCachedAccount = useCache && TryGetCached(UserCacheKey(userId), now, out account);
        var hasCachedSession = sessionId is null || (useCache && TryGetCached(SessionCacheKey(sessionId), now, out sessionLive));

        if (!hasCachedAccount && !hasCachedSession)
        {
            // Combine user + session checks into a single connection and single SQL round-trip on cache miss / SSE bypass.
            var combined = await LoadAccountAndSessionAsync(userId, sessionId!, cancellationToken).ConfigureAwait(false);
            account = combined?.Account;
            if (useCache) SetCached(UserCacheKey(userId), account, now);

            if (ValidateAccount(principal, account, stamp) is { } accountFailure) return accountFailure;
            if (useCache) SetCached(SessionCacheKey(sessionId!), combined!.SessionLive, now);
            if (!combined!.SessionLive) return "The session was signed out; sign in again.";
            return null;
        }

        if (!hasCachedAccount)
        {
            account = await LoadAsync(userId, cancellationToken).ConfigureAwait(false);
            if (useCache) SetCached(UserCacheKey(userId), account, now);
        }

        if (ValidateAccount(principal, account, stamp) is { } failure) return failure;

        if (sessionId is not null)
        {
            if (!hasCachedSession)
            {
                sessionLive = await SessionIsLiveAsync(sessionId, cancellationToken).ConfigureAwait(false);
                if (useCache) SetCached(SessionCacheKey(sessionId), sessionLive, now);
            }

            if (!sessionLive) return "The session was signed out; sign in again.";
        }

        return null;
    }

    private string? ValidateAccount(ClaimsPrincipal principal, SessionAccount? account, string stamp)
    {
        if (account is null) return "The account is inactive or no longer exists.";
        if (!string.Equals(account.Stamp, stamp, StringComparison.Ordinal))
            return "The account credentials changed; sign in again.";
        if (principal.HasClaim(CpnucleoClaimTypes.Admin, "true") && !AdminLogins.Contains(configuration, account.Login))
            return "Administrator access was revoked.";
        return null;
    }

    public void InvalidateUser(Guid userId) => cache.Remove(UserCacheKey(userId));

    public void InvalidateSession(string sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
            cache.Remove(SessionCacheKey(sessionId));
    }

    /// <summary>The OpenID Connect session id claim.</summary>
    public const string SessionIdClaimType = "sid";

    private bool TryGetCached<TValue>(object key, DateTimeOffset now, out TValue value)
    {
        if (cache.TryGetValue(key, out CachedEntry<TValue>? cached) && cached is not null && cached.ExpiresAt > now)
        {
            value = cached.Value;
            return true;
        }

        value = default!;
        return false;
    }

    private void SetCached<TValue>(object key, TValue value, DateTimeOffset now) =>
        cache.Set(key, new CachedEntry<TValue>(value, now + CacheDuration), CacheDuration);

    private static (string Kind, Guid Id) UserCacheKey(Guid userId) => ("cpnucleo-session", userId);

    private static (string Kind, string Id) SessionCacheKey(string sessionId) => ("cpnucleo-oidc-session", sessionId);

    private async Task<bool> SessionIsLiveAsync(string sessionId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """SELECT EXISTS (SELECT 1 FROM "IdentitySessions" WHERE "Id" = @sessionId AND "EndedAt" IS NULL)""",
            new { sessionId }, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private async Task<SessionAccount?> LoadAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var row = await connection.QuerySingleOrDefaultAsync<(string? Login, string? Password)?>(new CommandDefinition(
            """SELECT "Login", "Password" FROM "Users" WHERE "Id" = @Id AND "Active" """,
            new { Id = userId }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return row is { } value ? new SessionAccount(value.Login, SecurityStamp.Compute(value.Password, value.Login)) : null;
    }

    private async Task<AccountAndSession?> LoadAccountAndSessionAsync(Guid userId, string sessionId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var row = await connection.QuerySingleOrDefaultAsync<(string? Login, string? Password, bool SessionLive)?>(new CommandDefinition(
            """
            SELECT "Login", "Password",
                   EXISTS (SELECT 1 FROM "IdentitySessions" WHERE "Id" = @SessionId AND "EndedAt" IS NULL) AS "SessionLive"
            FROM "Users"
            WHERE "Id" = @Id AND "Active"
            """,
            new { Id = userId, SessionId = sessionId }, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return row is { } value
            ? new AccountAndSession(new SessionAccount(value.Login, SecurityStamp.Compute(value.Password, value.Login)), value.SessionLive)
            : null;
    }

    private sealed record CachedEntry<TValue>(TValue Value, DateTimeOffset ExpiresAt);

    private sealed record SessionAccount(string? Login, string Stamp);

    private sealed record AccountAndSession(SessionAccount Account, bool SessionLive);
}
