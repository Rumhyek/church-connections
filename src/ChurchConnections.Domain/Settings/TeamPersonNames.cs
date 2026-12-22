using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Settings;

/// <summary>Turns a Person into the name the Teams section shows.</summary>
internal static class TeamPersonNames
{
    /// <summary>Names a Person "First Last".</summary>
    /// <param name="person">The Person.</param>
    /// <returns>The Person as the Teams section lists them.</returns>
    public static TeamPerson Of(Person person) => new(person.Id, $"{person.FirstName} {person.LastName}".Trim());
}
