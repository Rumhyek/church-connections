namespace ChurchConnections.Domain.Data;

/// <summary>
/// Marks a join row that belongs to an <see cref="IAuditedRecord"/>. Adding or removing one is audited as a change to
/// the record that owns it, listed under <see cref="SetName"/>.
/// </summary>
/// <remarks>
/// Implemented explicitly so that Entity Framework does not map the members. See <see cref="AuditEntry"/>.
/// </remarks>
public interface IAuditedJoinRow
{
    /// <summary>The entity type of the audited record the row belongs to.</summary>
    Type OwnerType { get; }

    /// <summary>The identifier of the audited record the row belongs to.</summary>
    int OwnerId { get; }

    /// <summary>The name the set is recorded under in the audit entry, for example <c>AcceptedKindIds</c>.</summary>
    string SetName { get; }

    /// <summary>The identifier of the other side of the join: the Kind, Reason, Person and so on.</summary>
    int MemberId { get; }
}
