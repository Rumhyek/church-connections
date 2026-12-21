using System.Text.Json;
using System.Text.Json.Serialization;
using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// Works out what to write to the audit table from the changes the context is about to save. It is taken before the
/// save, because the tracker forgets the original values afterwards, and turned into <see cref="AuditEntry"/> rows
/// after it, because a new row's identifier does not exist before.
/// </summary>
/// <remarks>
/// One entry is written for each audited record that changed, however many of its join rows changed with it. The
/// join rows are described by <see cref="IAuditedJoinRow"/>. See <see cref="ChurchConnectionsContext"/>.
/// </remarks>
internal sealed class AuditRecorder
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    private readonly List<Draft> drafts = [];
    private readonly List<(IAuditedJoinRow Row, bool Added)> joinChanges = [];

    public bool IsEmpty => drafts.Count == 0 && joinChanges.Count == 0;

    /// <summary>Reads the audited changes out of the tracker.</summary>
    public static AuditRecorder Capture(ChangeTracker tracker)
    {
        var recorder = new AuditRecorder();

        foreach (var entry in tracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            if (entry.Entity is IAuditedRecord record)
            {
                recorder.CaptureRecord(entry, record);
            }
            else if (entry.Entity is IAuditedJoinRow join && entry.State is EntityState.Added or EntityState.Deleted)
            {
                recorder.joinChanges.Add((join, entry.State == EntityState.Added));
            }
        }

        return recorder;
    }

    private void CaptureRecord(EntityEntry entry, IAuditedRecord record)
    {
        var draft = new Draft(record);
        switch (entry.State)
        {
            case EntityState.Added:
                draft.Action = AuditAction.Added;
                foreach (var property in entry.Properties.Where(p => p.Metadata.Name != nameof(IAuditedRecord.Id)))
                {
                    draft.After[property.Metadata.Name] = property.CurrentValue;
                }

                break;

            case EntityState.Deleted:
                draft.Action = AuditAction.Removed;
                foreach (var property in entry.Properties)
                {
                    draft.Before[property.Metadata.Name] = property.OriginalValue;
                }

                break;

            default:
                foreach (var property in entry.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)))
                {
                    draft.Before[property.Metadata.Name] = property.OriginalValue;
                    draft.After[property.Metadata.Name] = property.CurrentValue;
                }

                if (draft.Before.Count == 0)
                {
                    return;
                }

                // Setting IsDeleted is how a record is removed, so it is audited as removal and not as a change.
                draft.Action = draft.After.TryGetValue(nameof(Data.ISoftDeletable.IsDeleted), out var isDeleted) && isDeleted is true
                    ? AuditAction.Removed
                    : AuditAction.Changed;
                break;
        }

        drafts.Add(draft);
    }

    /// <summary>Builds the entries to write, once the save has given every new record its identifier.</summary>
    public List<AuditEntry> ToEntries(int churchId, int? loginId, DateTimeOffset now)
    {
        var byRecord = drafts.ToDictionary(d => (d.Record!.GetType(), d.Record!.Id));

        foreach (var (row, added) in joinChanges)
        {
            var key = (row.OwnerType, row.OwnerId);
            if (!byRecord.TryGetValue(key, out var draft))
            {
                draft = new Draft(null) { Action = AuditAction.Changed, OwnerKey = key };
                byRecord[key] = draft;
                drafts.Add(draft);
            }

            var side = added ? draft.After : draft.Before;
            if (!side.TryGetValue(row.SetName, out var members))
            {
                members = new List<int>();
                side[row.SetName] = members;
            }

            ((List<int>)members!).Add(row.MemberId);
        }

        return drafts.Select(draft =>
        {
            var (type, id) = draft.Record is null ? draft.OwnerKey : (draft.Record.GetType(), draft.Record.Id);
            return new AuditEntry
            {
                ChurchId = churchId,
                RecordType = type.Name,
                RecordId = id,
                LoginId = loginId,
                OccurredAt = now,
                Action = draft.Action,
                BeforeJson = draft.Action == AuditAction.Added || draft.Before.Count == 0 ? null : JsonSerializer.Serialize(draft.Before, Json),
                AfterJson = draft.Action == AuditAction.Removed && draft.After.Count == 0 ? null : JsonSerializer.Serialize(draft.After, Json),
            };
        }).ToList();
    }

    private sealed class Draft(IAuditedRecord? record)
    {
        public IAuditedRecord? Record { get; } = record;

        public (Type, int) OwnerKey { get; init; }

        public AuditAction Action { get; set; }

        public Dictionary<string, object?> Before { get; } = [];

        public Dictionary<string, object?> After { get; } = [];
    }
}
