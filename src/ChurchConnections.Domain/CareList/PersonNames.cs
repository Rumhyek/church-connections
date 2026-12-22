namespace ChurchConnections.Domain.CareList;

/// <summary>A Person as the Care list names them.</summary>
/// <param name="Id">The Person.</param>
/// <param name="HouseholdId">Their Household.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
internal sealed record PersonName(int Id, int HouseholdId, string FirstName, string LastName);

/// <summary>The names a Care list read needs: every Person of the church, and the Households its rows are for.</summary>
/// <param name="persons">Persons by identifier.</param>
/// <param name="households">Household names by identifier, for the Households of its rows.</param>
internal sealed class PersonNames(IReadOnlyDictionary<int, PersonName> persons, IReadOnlyDictionary<int, string> households)
{
    /// <summary>Whether the Person is known: in the directory and not removed.</summary>
    public bool Knows(int personId) => persons.ContainsKey(personId);

    /// <summary>The Person's full name.</summary>
    public string PersonName(int personId) => persons.TryGetValue(personId, out var p) ? CareListWording.FullName(p.FirstName, p.LastName) : "Someone";

    /// <summary>The Person's first name.</summary>
    public string FirstName(int personId) => persons.TryGetValue(personId, out var p) ? p.FirstName : "Someone";

    /// <summary>The Person's initials.</summary>
    public string Initials(int personId) => persons.TryGetValue(personId, out var p) ? CareListWording.Initials(p.FirstName, p.LastName) : "?";

    /// <summary>The Household's display name, "The Quill household".</summary>
    public string HouseholdName(int householdId) => households.TryGetValue(householdId, out var name) ? $"The {name} household" : "A household";

    /// <summary>The Persons of a Household, lowest identifier first.</summary>
    public IReadOnlyList<int> MembersOf(int householdId) => persons.Values.Where(p => p.HouseholdId == householdId).Select(p => p.Id).Order().ToList();
}
