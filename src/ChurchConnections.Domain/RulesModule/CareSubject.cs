using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>What a Rule is tracking: one Person or one Household. The identifier is that of a Person or of a Household according to <see cref="Unit"/>.</summary>
/// <param name="Unit">Whether <paramref name="Id"/> is a Person's or a Household's.</param>
/// <param name="Id">The Person's or Household's identifier.</param>
public readonly record struct CareSubject(Unit Unit, int Id)
{
    /// <summary>A Person.</summary>
    /// <param name="personId">The Person's identifier.</param>
    /// <returns>The subject.</returns>
    public static CareSubject OfPerson(int personId) => new(Unit.Person, personId);

    /// <summary>A Household.</summary>
    /// <param name="householdId">The Household's identifier.</param>
    /// <returns>The subject.</returns>
    public static CareSubject OfHousehold(int householdId) => new(Unit.Household, householdId);
}
