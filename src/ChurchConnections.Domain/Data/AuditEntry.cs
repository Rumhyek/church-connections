using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// One recorded change to a Connection, Circumstance, Assignment, Standing assignment or Rule. Written by the context
/// when it saves, never by a caller, and read by a person, rarely. Nothing joins on it.
/// </summary>
/// <remarks>
/// The kinds of record are named in <see cref="IAuditedRecord"/> and <see cref="IAuditedJoinRow"/>; the action is the
/// enum <see cref="AuditAction"/>, mirrored by <see cref="EnumLookup{TEnum}"/>.
/// </remarks>
public class AuditEntry : IChurchScoped
{
    /// <summary>The entry's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The name of the kind of record that changed, for example <c>Connection</c>.</summary>
    public required string RecordType { get; set; }

    /// <summary>The identifier of the row that changed.</summary>
    public int RecordId { get; set; }

    /// <summary>The identifier of the Login that made the change, or <see langword="null"/> when no Login was signed in.</summary>
    public int? LoginId { get; set; }

    /// <summary>When the change was saved.</summary>
    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>Whether the record was added, changed or removed.</summary>
    public AuditAction Action { get; set; }

    /// <summary>
    /// The values before the change as JSON, or <see langword="null"/> for an added record. Holds only the properties
    /// that changed when the record was changed, and the sets of join rows that lost members. JSON because the shape
    /// differs per kind of record and the text is read by a person and never queried (ADR 0009).
    /// </summary>
    public string? BeforeJson { get; set; }

    /// <summary>
    /// The values after the change as JSON, or <see langword="null"/> for a record that was deleted. Holds only the
    /// properties that changed when the record was changed, and the sets of join rows that gained members. JSON for the
    /// same reason as <see cref="BeforeJson"/>.
    /// </summary>
    public string? AfterJson { get; set; }
}
