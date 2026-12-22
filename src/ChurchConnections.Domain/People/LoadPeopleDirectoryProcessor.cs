using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.People;

/// <summary>Loads the <see cref="PeopleDirectory"/>. See <see cref="ILoadPeopleDirectoryProcessor"/>.</summary>
/// <param name="contexts">Makes the context that reads names.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="time">The clock.</param>
public sealed class LoadPeopleDirectoryProcessor(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor access,
    TimeProvider time) : ILoadPeopleDirectoryProcessor
{
    /// <inheritdoc />
    public async Task<PeopleDirectory> LoadAsync(string? searchText = null, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(cancellationToken);
        var loaded = await snapshots.LoadAsync(cancellationToken);
        var today = CareListDay.Today(time);
        var worst = RuleStates.WorstStateByPerson(loaded.Snapshot, loaded.FineTuning, today);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var households = await context.Households.AsNoTracking().Select(h => new DirectoryHousehold(h.Id, h.Name, h.Address)).ToListAsync(cancellationToken);
        var statuses = await context.MembershipStatuses.AsNoTracking().IncludingDeleted()
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
            .Select(s => new DirectoryMembershipStatus(s.Id, s.Name, s.CountsAsActive))
            .ToListAsync(cancellationToken);
        var activeStatusIds = statuses.Where(s => s.CountsAsActive).Select(s => s.Id).ToHashSet();
        var matchingSearch = PersonNameSearch.Words(searchText).Count == 0
            ? null
            : (await context.Persons.WhereNameContainsEveryWord(searchText).Select(p => p.Id).ToListAsync(cancellationToken)).ToHashSet();
        var persons = await context.Persons.AsNoTracking().OrderBy(p => p.Id)
            .Select(p => new { p.Id, p.HouseholdId, p.FirstName, p.LastName, p.MembershipStatusId })
            .ToListAsync(cancellationToken);

        return new PeopleDirectory(
            households,
            persons.Select(p => new DirectoryPerson(
                p.Id, p.HouseholdId, CareListWording.FullName(p.FirstName, p.LastName), p.MembershipStatusId,
                activeStatusIds.Contains(p.MembershipStatusId), matchingSearch is null || matchingSearch.Contains(p.Id), worst.TryGetValue(p.Id, out var state) ? state : null)).ToList(),
            statuses);
    }
}
