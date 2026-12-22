using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.People;

/// <summary>
/// Gets the People list. Everything is decided here and in the <see cref="PeopleDirectory"/> it reads: the page only draws
/// what it receives. See <see cref="IGetPeopleListService"/>.
/// </summary>
/// <param name="directory">Loads the directory.</param>
public sealed class GetPeopleListService(ILoadPeopleDirectoryProcessor directory) : IGetPeopleListService
{
    /// <inheritdoc />
    public async Task<PeopleList> GetAsync(PeopleListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(query.HouseholdsToReturn);
        var loaded = await directory.LoadAsync(query.SearchText, cancellationToken);
        if (query.AttentionFilters?.Contains(PeopleAttentionFilter.FlaggedByImport) == true && !loaded.CanSeeImportFlags)
        {
            throw new NotPermittedException("Only an Admin may list the Persons the Import flagged.");
        }

        var offeredTypeIds = loaded.CircumstanceTypes.Select(t => t.Id).ToHashSet();
        if (query.CircumstanceTypeIds?.Any(id => !offeredTypeIds.Contains(id)) == true)
        {
            // Not offered means the caller may not see the type in full, so filtering on it would disclose what its label hides.
            throw new NotPermittedException("You may not filter on a Circumstance you cannot see.");
        }

        var teamNames = loaded.Teams.ToDictionary(t => t.Id, t => t.Name);
        var statusNames = loaded.MembershipStatuses.ToDictionary(s => s.Id, s => s.Name);

        var listed = loaded.Persons.Where(p => query.IncludeInactive || p.CountsAsActive).ToList();
        var matching = listed.Where(p => Matches(p, query)).Select(p => p.Id).ToHashSet();
        var membersByHousehold = listed.ToLookup(p => p.HouseholdId);

        var households = loaded.Households
            .Where(h => membersByHousehold[h.Id].Any(p => matching.Contains(p.Id)))
            .OrderBy(h => h.Name, StringComparer.OrdinalIgnoreCase).ThenBy(h => h.Id)
            .ToList();

        return new PeopleList(
            households.Count,
            households.Sum(h => membersByHousehold[h.Id].Count(p => matching.Contains(p.Id))),
            households.Take(query.HouseholdsToReturn)
                .Select(h => new PeopleListHousehold(
                    h.Id, h.Name, h.Address,
                    membersByHousehold[h.Id].Select(p => Member(p, matching.Contains(p.Id), statusNames, TeamNamesOf(p, query, teamNames))).ToList()))
                .ToList());
    }

    private static PeopleListMember Member(DirectoryPerson person, bool matches, IReadOnlyDictionary<int, string> statusNames, IReadOnlyList<string> caregiverOnTeamNames) =>
        new(person.Id, person.Name, matches, person.State, person.IsUncovered,
            person.Circumstances.Select(c => new PeopleListCircumstance(c.Label, c.IsReplacement, c.ReviewDate, c.ReviewDateHasPassed)).ToList(),
            statusNames[person.MembershipStatusId], person.ImportFlagText, caregiverOnTeamNames);

    private static IReadOnlyList<string> TeamNamesOf(DirectoryPerson person, PeopleListQuery query, IReadOnlyDictionary<int, string> teamNames) =>
        query.TeamIds is not { Count: > 0 }
            ? []
            : person.CaregiverTeamIds.Where(query.TeamIds.Contains).Where(teamNames.ContainsKey).Select(id => teamNames[id]).ToList();

    // Within a group any pressed chip applies; across groups every group with a pressed chip must.
    private static bool Matches(DirectoryPerson person, PeopleListQuery query) =>
        person.MatchesSearch
        && (query.AttentionFilters is not { Count: > 0 } || query.AttentionFilters.Any(filter => filter switch
        {
            PeopleAttentionFilter.Uncovered => person.IsUncovered,
            PeopleAttentionFilter.UpForReview => person.IsUpForReview,
            _ => person.IsFlaggedByImport,
        }))
        && (query.States is not { Count: > 0 } || (person.State is { } state && query.States.Contains(state)))
        && (query.MembershipStatusIds is not { Count: > 0 } || query.MembershipStatusIds.Contains(person.MembershipStatusId))
        && (query.CircumstanceTypeIds is not { Count: > 0 } || person.Circumstances.Any(c => c.TypeId is { } type && query.CircumstanceTypeIds.Contains(type)))
        && (query.TeamIds is not { Count: > 0 } || person.CaregiverTeamIds.Any(query.TeamIds.Contains));
}
