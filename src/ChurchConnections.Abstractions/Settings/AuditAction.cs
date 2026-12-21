namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// What happened to an audited record. The data model mirrors this enum with a seeded lookup table, and an audit
/// entry refers to it by foreign key.
/// </summary>
public enum AuditAction
{
    /// <summary>The record was created.</summary>
    Added = 1,

    /// <summary>The record was changed, including a change to the rows that belong to it.</summary>
    Changed = 2,

    /// <summary>The record was removed, either deleted or marked <c>IsDeleted</c>.</summary>
    Removed = 3,
}
