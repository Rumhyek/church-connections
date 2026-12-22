using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// A group of Caregivers who share responsibility for some kind of care. A configurable list. Its Coordinator is a
/// column here, not a Role (ADR 0010). Audited, so a change of Coordinator or Team type is on record.
/// </summary>
public class Team : IChurchScoped, ISoftDeletable, IAuditedRecord
{
    /// <summary>The Team's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Team's name.</summary>
    public required string Name { get; set; }

    /// <summary>How the Team works. Set by an Admin and never derived from its Rules. Mirrored by a lookup table; see <see cref="TeamType"/>.</summary>
    public TeamType Type { get; set; }

    /// <summary>
    /// The Person who runs the Team. A foreign key to this Team's own <see cref="TeamCaregiver"/> row, so the database
    /// refuses a Coordinator who is not one of the Team's Caregivers. Empty only while the Team has no Caregivers yet.
    /// One Person may coordinate several Teams.
    /// </summary>
    public int? CoordinatorId { get; set; }

    /// <summary>The place of the Team in pickers, lowest first.</summary>
    public int SortOrder { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <summary>The Team's Caregivers.</summary>
    public List<TeamCaregiver> Caregivers { get; set; } = [];
}
