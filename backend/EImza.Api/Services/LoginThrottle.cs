using Microsoft.Extensions.Caching.Memory;

namespace EImza.Api.Services;

/// <summary>
/// Admin girişinde kaba kuvvet korumasi: kullanıcı adı başına ard arda hatalı
/// denemeleri sayar; eşik aşılınca belirli süre kilitler (in-memory).
/// </summary>
public class LoginThrottle(IMemoryCache cache)
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    private sealed class Attempt
    {
        public int Failures { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
    }

    private static string Key(string username) => $"login-throttle:{username.ToLowerInvariant()}";

    /// <summary>Kilitliyse true ve kalan süre (saniye); değilse false.</summary>
    public bool IsLocked(string username, out int retryAfterSeconds)
    {
        retryAfterSeconds = 0;
        if (cache.TryGetValue<Attempt>(Key(username), out var a) && a?.LockedUntil is { } until)
        {
            var remaining = until - DateTimeOffset.UtcNow;
            if (remaining > TimeSpan.Zero)
            {
                retryAfterSeconds = (int)Math.Ceiling(remaining.TotalSeconds);
                return true;
            }
        }
        return false;
    }

    public void RegisterFailure(string username)
    {
        var a = cache.GetOrCreate(Key(username), e =>
        {
            e.SlidingExpiration = LockDuration;
            return new Attempt();
        })!;

        a.Failures++;
        if (a.Failures >= MaxFailures)
            a.LockedUntil = DateTimeOffset.UtcNow.Add(LockDuration);

        cache.Set(Key(username), a, LockDuration);
    }

    public void Reset(string username) => cache.Remove(Key(username));
}
