using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Security;

/// <summary>
/// Shared bounded per-key brute-force lockout throttle used by login and password-change endpoints.
/// After <see cref="MaximumFailures"/> failed attempts within <see cref="Window"/>, the key is
/// locked for <see cref="Lockout"/>. Locked entries retain high cache priority so cache pressure
/// from unrelated keys does not silently evict active lockouts.
/// </summary>
public sealed class AttemptThrottle<TKey> : IDisposable where TKey : notnull
{
    public const int DefaultMaximumFailures = 5;
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan DefaultLockout = TimeSpan.FromMinutes(15);

    private readonly TimeProvider _timeProvider;
    private readonly MemoryCache _attempts;
    private readonly Lock _gate = new();

    public int MaximumFailures { get; }
    public TimeSpan Window { get; }
    public TimeSpan Lockout { get; }

    public AttemptThrottle(
        TimeProvider timeProvider,
        int maximumFailures = DefaultMaximumFailures,
        TimeSpan? window = null,
        TimeSpan? lockout = null,
        int sizeLimit = 100_000)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumFailures, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(sizeLimit, 1);

        _timeProvider = timeProvider;
        MaximumFailures = maximumFailures;
        Window = window ?? DefaultWindow;
        Lockout = lockout ?? DefaultLockout;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(Window, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(Lockout, TimeSpan.Zero);

        _attempts = new MemoryCache(new MemoryCacheOptions { SizeLimit = sizeLimit });
    }

    /// <summary>How long the caller must wait before trying this key again, if it is locked.</summary>
    public TimeSpan? RetryAfter(TKey key)
    {
        lock (_gate)
        {
            if (!_attempts.TryGetValue(key, out Attempts? state) || state!.LockedUntil is not { } until)
                return null;

            var remaining = until - _timeProvider.GetUtcNow();
            return remaining > TimeSpan.Zero ? remaining : null;
        }
    }

    public void RecordFailure(TKey key)
    {
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            if (_attempts.TryGetValue(key, out Attempts? state))
            {
                // Preserve an active lockout even if the original failure window has elapsed.
                if (state!.LockedUntil is { } until && until > now)
                    return;

                if (now - state.WindowStartedAt > Window || state.LockedUntil <= now)
                    state = new Attempts(now, 0, null);
            }
            else
            {
                state = new Attempts(now, 0, null);
            }

            state = state with { Failures = state.Failures + 1 };
            var isLocked = state.Failures >= MaximumFailures;
            if (isLocked)
                state = state with { LockedUntil = now + Lockout };

            var expiration = isLocked
                ? Lockout
                : MaxPositive(state.WindowStartedAt + Window - now, TimeSpan.FromSeconds(1));

            _attempts.Set(key, state, new MemoryCacheEntryOptions
            {
                Size = 1,
                Priority = isLocked ? CacheItemPriority.High : CacheItemPriority.Normal,
                AbsoluteExpirationRelativeToNow = expiration
            });
        }
    }

    public void RecordSuccess(TKey key)
    {
        lock (_gate)
        {
            _attempts.Remove(key);
        }
    }

    public void Dispose() => _attempts.Dispose();

    private static TimeSpan MaxPositive(TimeSpan value, TimeSpan minimum) => value > minimum ? value : minimum;

    private sealed record Attempts(DateTimeOffset WindowStartedAt, int Failures, DateTimeOffset? LockedUntil);
}
