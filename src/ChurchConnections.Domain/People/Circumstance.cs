using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>
/// Something true of a Person that affects the care they should receive. A Person may have several at once. Audited.
/// It does not end by itself when its review date passes: a leader ends or extends it.
/// </summary>
public class Circumstance : IChurchScoped, IAuditedRecord
{
    /// <summary>The Circumstance's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Person it is true of.</summary>
    public int PersonId { get; set; }

    /// <summary>The Person it is true of.</summary>
    public Person? Person { get; set; }

    /// <summary>The type of Circumstance.</summary>
    public int CircumstanceTypeId { get; set; }

    /// <summary>The type of Circumstance.</summary>
    public CircumstanceType? CircumstanceType { get; set; }

    /// <summary>The first day it was in force. One of the three dates that say when a Rule began covering someone (ADR 0011).</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>The day a leader is prompted to end or extend it. Empty for an ongoing Circumstance.</summary>
    public DateOnly? ReviewDate { get; set; }

    /// <summary>The last day it was in force. Empty while it is in force. An ended Circumstance is kept so a Timeline can draw its band.</summary>
    public DateOnly? EndDate { get; set; }
}
