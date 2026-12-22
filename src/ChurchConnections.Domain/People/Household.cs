using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>A group of Persons who live together. A Household may be one Person.</summary>
public class Household : IChurchScoped, ISoftDeletable
{
    /// <summary>The Household's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The name the Household is known by, usually the family name.</summary>
    public required string Name { get; set; }

    /// <summary>The Household's address. The Source system is master for it.</summary>
    public string? Address { get; set; }

    /// <summary>The Source system's key for the Household, if it has one.</summary>
    public string? SourceHouseholdKey { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <summary>The Persons in the Household.</summary>
    public List<Person> Persons { get; set; } = [];
}
