using System.Collections.Concurrent;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Counts wrong sign-in codes for an email that has no Login and locks it for the same length of time and after the same
/// number of attempts as a Login that exists, so the sign-in page answers the same way whether or not an email has a Login
/// (spec #5, story 12). It is held in memory only: nothing about an address that has no Login is written down.
/// </summary>
/// <remarks>
/// A singleton, because the count must outlive one request. Used by <see cref="VerifySignInCodeService"/>, which keeps the
/// count of a Login that exists on the Login itself.
/// </remarks>
public sealed class UnknownEmailAttempts
{
    /// <summary>The most addresses kept at once, so a stream of invented addresses cannot grow the memory without bound.</summary>
    private const int Capacity = 10_000;

    private readonly ConcurrentDictionary<string, Entry> entries = new();

    /// <summary>Whether the address is locked out at the time.</summary>
    /// <param name="email">The address, normalized.</param>
    /// <param name="now">The time.</param>
    /// <returns><see langword="true"/> while locked.</returns>
    public bool IsLockedOut(string email, DateTimeOffset now) =>
        entries.TryGetValue(email, out var entry) && entry.LockoutEnd is { } end && end > now;

    /// <summary>Counts one wrong code for the address.</summary>
    /// <param name="email">The address, normalized.</param>
    /// <param name="now">The time.</param>
    /// <param name="maxWrongCodes">How many wrong codes lock the address.</param>
    /// <param name="lockoutLength">How long it stays locked.</param>
    /// <returns><see langword="true"/> when this attempt locked it.</returns>
    public bool RecordWrongCode(string email, DateTimeOffset now, int maxWrongCodes, TimeSpan lockoutLength)
    {
        if (entries.Count >= Capacity)
        {
            foreach (var stale in entries.Where(e => e.Value.LockoutEnd is null || e.Value.LockoutEnd <= now).Select(e => e.Key).ToList())
            {
                entries.TryRemove(stale, out _);
            }
        }

        var locked = false;
        entries.AddOrUpdate(
            email,
            _ => Count(new Entry(0, null), now, maxWrongCodes, lockoutLength, out locked),
            (_, existing) => Count(existing, now, maxWrongCodes, lockoutLength, out locked));
        return locked;
    }

    private static Entry Count(Entry entry, DateTimeOffset now, int maxWrongCodes, TimeSpan lockoutLength, out bool locked)
    {
        var failed = entry.LockoutEnd is { } end && end <= now ? 1 : entry.Failed + 1;
        locked = failed >= maxWrongCodes;
        return locked ? new Entry(0, now + lockoutLength) : new Entry(failed, null);
    }

    private sealed record Entry(int Failed, DateTimeOffset? LockoutEnd);
}
