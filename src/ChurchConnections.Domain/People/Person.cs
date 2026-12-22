using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Import;

namespace ChurchConnections.Domain.People;

/// <summary>
/// Anyone in the directory, whether or not they are a formal member of the church. Every Person belongs to exactly one
/// <see cref="Household"/> and has exactly one <see cref="MembershipStatus"/>.
/// </summary>
public class Person : IChurchScoped, ISoftDeletable
{
    /// <summary>The Person's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Person's first name. The Source system is master for it.</summary>
    public required string FirstName { get; set; }

    /// <summary>The Person's last name. The Source system is master for it.</summary>
    public required string LastName { get; set; }

    /// <summary>The Person's phone number, if the Source system has one.</summary>
    public string? Phone { get; set; }

    /// <summary>The Person's email address, if the Source system has one.</summary>
    public string? Email { get; set; }

    /// <summary>The Person's date of birth, if the Source system has one. The Source system is master for it.</summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>The Source system the Person was imported from.</summary>
    public int SourceSystemId { get; set; }

    /// <summary>The Source system that holds <see cref="SourcePersonId"/>.</summary>
    public SourceSystem? SourceSystem { get; set; }

    /// <summary>
    /// The Source system's own identifier for the Person, unique per church and Source system. Import matches on it,
    /// so a repeat Import updates a Person and never duplicates one.
    /// </summary>
    public required string SourcePersonId { get; set; }

    /// <summary>The Household the Person belongs to.</summary>
    public int HouseholdId { get; set; }

    /// <summary>The Household the Person belongs to.</summary>
    public Household? Household { get; set; }

    /// <summary>The Person's single Membership status.</summary>
    public int MembershipStatusId { get; set; }

    /// <summary>The Person's single Membership status.</summary>
    public MembershipStatus? MembershipStatus { get; set; }

    /// <summary>
    /// The day <see cref="MembershipStatusId"/> was last set, by an Import or an Admin. It is one of the three dates
    /// that say when a Rule began covering someone (ADR 0011).
    /// </summary>
    public DateOnly MembershipStatusSetOn { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
