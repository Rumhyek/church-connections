using ChurchConnections.Abstractions.People;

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
        var statusNames = loaded.MembershipStatuses.ToDictionary(s => s.Id, s => s.Name);

        var listed = loaded.Persons.Where(p => query.IncludeInactive || p.IsActive).ToList();
        var matching = listed
            .Where(p => p.MatchesSearch)
            .Select(p => p.Id)
            .ToHashSet();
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
                    membersByHousehold[h.Id]
                        .Select(p => new PeopleListMember(p.Id, p.Name, matching.Contains(p.Id), p.State, false, [], statusNames[p.MembershipStatusId], null, []))
                        .ToList()))
                .ToList());
    }
}
