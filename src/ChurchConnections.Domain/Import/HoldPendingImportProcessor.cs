using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace ChurchConnections.Domain.Import;

/// <summary>Holds pending Imports in memory. See <see cref="IHoldPendingImportProcessor"/>.</summary>
/// <param name="time">The clock, to drop a file nobody came back for.</param>
public sealed class HoldPendingImportProcessor(TimeProvider time) : IHoldPendingImportProcessor
{
    /// <summary>How long an uploaded file is kept when nobody previews or confirms it.</summary>
    public static readonly TimeSpan HeldFor = TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<string, (PendingImport Pending, DateTimeOffset Expires)> held = new();

    /// <inheritdoc />
    public string Hold(PendingImport pending)
    {
        DropExpired();
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        held[id] = (pending, time.GetUtcNow() + HeldFor);
        return id;
    }

    /// <inheritdoc />
    public PendingImport? Find(int churchId, string id)
    {
        DropExpired();
        if (!held.TryGetValue(id, out var entry) || entry.Pending.ChurchId != churchId)
        {
            return null;
        }

        held[id] = (entry.Pending, time.GetUtcNow() + HeldFor);
        return entry.Pending;
    }

    /// <inheritdoc />
    public void Release(int churchId, string id)
    {
        if (held.TryGetValue(id, out var entry) && entry.Pending.ChurchId == churchId)
        {
            held.TryRemove(id, out _);
        }
    }

    private void DropExpired()
    {
        var now = time.GetUtcNow();
        foreach (var (id, entry) in held)
        {
            if (entry.Expires <= now)
            {
                held.TryRemove(id, out _);
            }
        }
    }
}
