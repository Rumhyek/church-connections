using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Import;

/// <summary>A Person an Import flagged for a leader, for example because the Source system no longer lists them. Nothing is deleted automatically.</summary>
public class ImportFlag : IChurchScoped
{
    /// <summary>The flag's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The flagged Person.</summary>
    public int PersonId { get; set; }

    /// <summary>The flagged Person.</summary>
    public Person? Person { get; set; }

    /// <summary>The Import that raised the flag.</summary>
    public int ImportRunId { get; set; }

    /// <summary>The Import that raised the flag.</summary>
    public ImportRun? ImportRun { get; set; }

    /// <summary>Why the Person was flagged. Mirrored by a lookup table; see <see cref="ImportFlagReason"/>.</summary>
    public ImportFlagReason Reason { get; set; }

    /// <summary>What changed.</summary>
    public required string Description { get; set; }

    /// <summary>When a leader cleared the flag, or <see langword="null"/> while it stands.</summary>
    public DateTimeOffset? ClearedAt { get; set; }
}
