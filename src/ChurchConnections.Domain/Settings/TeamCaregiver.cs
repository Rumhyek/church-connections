using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// A Person's membership of a Team. A Person may be on several Teams and needs no Login. Removing a Caregiver sets
/// <see cref="IsDeleted"/>; adding the Person again clears it, because a Person is on a Team once.
/// </summary>
public class TeamCaregiver : IChurchScoped, ISoftDeletable
{
    /// <summary>The membership's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Team.</summary>
    public int TeamId { get; set; }

    /// <summary>The Team.</summary>
    public Team? Team { get; set; }

    /// <summary>The Caregiver.</summary>
    public int PersonId { get; set; }

    /// <summary>The Caregiver.</summary>
    public Person? Person { get; set; }

    /// <summary>The Caregiver's position in the Team's order, lowest first.</summary>
    public int Position { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
