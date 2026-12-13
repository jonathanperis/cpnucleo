namespace WebApi.Common.Services;

/// <summary>
/// Per-account protection for changing one's own password (<c>POST /me/password</c>), complementing
/// the per-IP rate limiter: after <see cref="MaximumFailures"/> wrong current passwords within
/// <see cref="Window"/>, the account's password changes are locked for <see cref="Lockout"/>, so a
/// stolen access token can't be used to guess the password. State is per instance.
/// </summary>
public sealed class PasswordChangeThrottle(TimeProvider timeProvider) : IDisposable
{
    public const int MaximumFailures = AttemptThrottle<Guid>.DefaultMaximumFailures;
    public static readonly TimeSpan Window = AttemptThrottle<Guid>.DefaultWindow;
    public static readonly TimeSpan Lockout = AttemptThrottle<Guid>.DefaultLockout;

    private readonly AttemptThrottle<Guid> inner = new(timeProvider);

    /// <summary>How long the account must wait before trying again, if it's locked.</summary>
    public TimeSpan? RetryAfter(Guid userId) => inner.RetryAfter(userId);

    public void RecordFailure(Guid userId) => inner.RecordFailure(userId);

    public void RecordSuccess(Guid userId) => inner.RecordSuccess(userId);

    public void Dispose() => inner.Dispose();
}
