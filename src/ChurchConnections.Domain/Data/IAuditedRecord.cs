namespace ChurchConnections.Domain.Data;

/// <summary>
/// Marks an entity whose every change is written to the audit table when the context saves: a Connection, a
/// Circumstance, an Assignment, a Standing assignment or a Rule.
/// </summary>
/// <remarks>See <see cref="AuditEntry"/> and <see cref="ChurchConnectionsContext"/>.</remarks>
public interface IAuditedRecord
{
    /// <summary>The row's identifier, recorded on its audit entries.</summary>
    int Id { get; }
}
