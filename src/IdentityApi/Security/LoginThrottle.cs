namespace IdentityApi.Security;

/// <summary>
/// Per-login brute-force protection that complements the per-IP rate limiter: after
/// <see cref="MaximumFailures"/> failed attempts within <see cref="Window"/>, the login is locked for
/// <see cref="Lockout"/> regardless of which addresses the attempts come from. State is per instance.
/// </summary>
public sealed class LoginThrottle(TimeProvider timeProvider) : IDisposable
{
    public const int MaximumFailures = AttemptThrottle<string>.DefaultMaximumFailures;
    public static readonly TimeSpan Window = AttemptThrottle<string>.DefaultWindow;
    public static readonly TimeSpan Lockout = AttemptThrottle<string>.DefaultLockout;

    private readonly AttemptThrottle<string> throttle = new(timeProvider, MaximumFailures, Window, Lockout);

    /// <summary>How long the caller must wait before trying this login again, if it's locked.</summary>
    public TimeSpan? RetryAfter(string normalizedLogin) => throttle.RetryAfter(normalizedLogin);

    public void RecordFailure(string normalizedLogin) => throttle.RecordFailure(normalizedLogin);

    public void RecordSuccess(string normalizedLogin) => throttle.RecordSuccess(normalizedLogin);

    public void Dispose() => throttle.Dispose();
}
