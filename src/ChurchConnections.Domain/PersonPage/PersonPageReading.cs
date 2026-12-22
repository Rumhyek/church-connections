using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>
/// What <see cref="GetPersonService"/> reads once for a Person and then shares between the parts it builds: the rules
/// module's snapshot, the names, the Care lists of every Team the page touches and the Suggestions on them. It also
/// holds the one place that says who is going on a row, so a Rule and a Need word it the same way.
/// </summary>
/// <param name="Snapshot">The church's data for the rules module.</param>
/// <param name="FineTuning">The church's Fine tuning values.</param>
/// <param name="Today">The church's today.</param>
/// <param name="Names">The names the page needs.</param>
/// <param name="Caller">Who is asking.</param>
/// <param name="Lists">Each Team's Care list, for every Team a Rule, a Need or an Assignment of the Person is on.</param>
/// <param name="Suggestions">Each of those Teams' Suggestions by row key.</param>
internal sealed record PersonPageReading(
    CareSnapshot Snapshot,
    FineTuningValues FineTuning,
    DateOnly Today,
    PersonPageNames Names,
    CurrentAccess Caller,
    Dictionary<int, TeamCareList> Lists,
    Dictionary<int, Dictionary<string, CareSuggestion>> Suggestions)
{
    /// <summary>
    /// Reads the Care lists and Suggestions of the Teams the Person's Rules, open Needs and (for a Committee Team they
    /// are a Caregiver on) Assignments sit on.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The Fine tuning values.</param>
    /// <param name="today">The church's today.</param>
    /// <param name="names">The names the page needs.</param>
    /// <param name="caller">Who is asking.</param>
    /// <param name="states">The states of the Rules that cover the Person.</param>
    /// <param name="openNeeds">The Person's open Needs.</param>
    /// <param name="teamsOfCaregiver">The Teams the Person is a Caregiver on.</param>
    /// <returns>The reading.</returns>
    public static PersonPageReading Of(
        CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today, PersonPageNames names, CurrentAccess caller,
        IReadOnlyList<RuleState> states, IReadOnlyList<NeedInput> openNeeds, IReadOnlyList<TeamInput> teamsOfCaregiver)
    {
        var teamIds = states.Select(s => snapshot.Rules.First(r => r.Id == s.RuleId).TeamId)
            .Concat(openNeeds.Select(n => n.TeamId))
            .Concat(teamsOfCaregiver.Where(t => t.Type == TeamType.Committee).Select(t => t.Id))
            .ToHashSet();
        return new PersonPageReading(
            snapshot, fineTuning, today, names, caller,
            teamIds.ToDictionary(id => id, id => TeamCare.Build(snapshot, fineTuning, today, id)),
            teamIds.ToDictionary(
                id => id,
                id => CareSuggestions.ForTeam(snapshot, fineTuning, today, id).ToDictionary(s => s.RowKey)));
    }

    /// <summary>Names a Person for the page.</summary>
    /// <param name="id">The Person's identifier.</param>
    /// <returns>The identifier with the Person's whole name, or an empty name for one that is not known.</returns>
    public PersonName NameOf(int id) => new(id, Names.Persons.TryGetValue(id, out var n) ? n.FullName : string.Empty);

    /// <summary>Says who is going on a Care list row, whether that is the caller, and who is suggested when no one is going.</summary>
    /// <param name="row">The row.</param>
    /// <param name="teamId">The Team whose list the row is on.</param>
    /// <returns>Who is going, whether it is the caller, and who is suggested.</returns>
    public (PersonName? Going, bool IsMine, PersonName? Suggested) WhoIsGoing(CareRow row, int teamId) =>
        row.GoingCaregiverId is { } going
            ? (NameOf(going), going == Caller.PersonId, null)
            : (null, false, Suggestions[teamId].TryGetValue(row.Key, out var suggestion) ? NameOf(suggestion.CaregiverId) : null);
}
