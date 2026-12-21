using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// A lasting pairing of a Caregiver with a Household, or as the exception a single Person, on a Team. Keyed on the Team
/// and with no reference to a Rule. Replacing one sets <see cref="IsDeleted"/> on the old row and adds a new one, so a
/// change can be undone. Audited.
/// </summary>
public class StandingAssignment : IChurchScoped, ISoftDeletable, IAuditedRecord
{
    /// <summary>The assignment's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Team. Together with <see cref="CaregiverId"/> a foreign key to the Team's Caregivers, so the Caregiver is on the Team.</summary>
    public int TeamId { get; set; }

    /// <summary>The Team.</summary>
    public Team? Team { get; set; }

    /// <summary>The Caregiver.</summary>
    public int CaregiverId { get; set; }

    /// <summary>The Caregiver.</summary>
    public Person? Caregiver { get; set; }

    /// <summary>The Household, or <see langword="null"/> for a single-Person exception. Exactly one of this and <see cref="PersonId"/> is set.</summary>
    public int? HouseholdId { get; set; }

    /// <summary>The Household.</summary>
    public Household? Household { get; set; }

    /// <summary>The single Person, or <see langword="null"/> for a Household. Exactly one of this and <see cref="HouseholdId"/> is set.</summary>
    public int? PersonId { get; set; }

    /// <summary>The single Person.</summary>
    public Person? Person { get; set; }

    /// <summary>The day the pairing began.</summary>
    public DateOnly BeganOn { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
