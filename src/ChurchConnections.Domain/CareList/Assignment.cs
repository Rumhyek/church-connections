using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// A decision that a particular Caregiver will make a particular due Connection. It is for either a Rule together with
/// the Person or Household it is due for, or a Need. It has no period and no end date: it lasts until its Connection is
/// completed, which the rules module works out, or until someone changes it. Unassigning sets <see cref="IsDeleted"/>.
/// Audited.
/// </summary>
public class Assignment : IChurchScoped, ISoftDeletable, IAuditedRecord
{
    /// <summary>The assignment's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Caregiver who will go.</summary>
    public int CaregiverId { get; set; }

    /// <summary>The Caregiver who will go.</summary>
    public Person? Caregiver { get; set; }

    /// <summary>The Rule it is due under. Set with exactly one of <see cref="PersonId"/> and <see cref="HouseholdId"/>, and never with <see cref="NeedId"/>.</summary>
    public int? RuleId { get; set; }

    /// <summary>The Rule it is due under.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The Person it is due for, under a Person Rule.</summary>
    public int? PersonId { get; set; }

    /// <summary>The Person it is due for.</summary>
    public Person? Person { get; set; }

    /// <summary>The Household it is due for, under a Household Rule.</summary>
    public int? HouseholdId { get; set; }

    /// <summary>The Household it is due for.</summary>
    public Household? Household { get; set; }

    /// <summary>The Need it is for, in place of a Rule.</summary>
    public int? NeedId { get; set; }

    /// <summary>The Need it is for.</summary>
    public Need? Need { get; set; }

    /// <summary>The day the decision was made.</summary>
    public DateOnly MadeOn { get; set; }

    /// <summary>The Login that made it.</summary>
    public int MadeByLoginId { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
