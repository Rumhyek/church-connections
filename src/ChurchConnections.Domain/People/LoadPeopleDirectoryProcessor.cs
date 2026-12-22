using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.People;

/// <summary>
/// Loads the <see cref="PeopleDirectory"/>. States, Uncovered and Up for review all come from the rules module, so they
/// agree with the Care list and the Person page; Circumstances pass through <see cref="FieldAccess"/> before they leave.
/// See <see cref="ILoadPeopleDirectoryProcessor"/>.
/// </summary>
/// <param name="contexts">Makes the context that reads names.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="fieldAccess">Makes the privacy scope for the read.</param>
/// <param name="time">The clock.</param>
public sealed class LoadPeopleDirectoryProcessor(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor access,
    IGetFieldAccessProcessor fieldAccess,
    TimeProvider time) : ILoadPeopleDirectoryProcessor
{
    /// <inheritdoc />
    public async Task<PeopleDirectory> LoadAsync(string? searchText = null, CancellationToken cancellationToken = default)
    {
        var now = await access.RequireAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);
        var loaded = await snapshots.LoadAsync(cancellationToken);
        var snapshot = loaded.Snapshot;
        var today = CareListDay.Today(time);
        var worst = RuleStates.WorstStateByPerson(snapshot, loaded.FineTuning, today);
        var uncovered = RuleCoverage.Uncovered(snapshot, today).ToHashSet();
        var reviews = CircumstanceReviews.UpForReview(snapshot, loaded.FineTuning, today).ToDictionary(r => r.CircumstanceId);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var households = await context.Households.AsNoTracking().Select(h => new DirectoryHousehold(h.Id, h.Name, h.Address)).ToListAsync(cancellationToken);
        var statuses = await context.MembershipStatuses.AsNoTracking().IncludingDeleted()
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
            .Select(s => new DirectoryMembershipStatus(s.Id, s.Name, s.CountsAsActive, s.IsDeleted))
            .ToListAsync(cancellationToken);
        var activeStatusIds = statuses.Where(s => s.CountsAsActive).Select(s => s.Id).ToHashSet();
        var matchingSearch = PersonNameSearch.Words(searchText).Count == 0
            ? null
            : (await context.Persons.WhereNameContainsEveryWord(searchText).Select(p => p.Id).ToListAsync(cancellationToken)).ToHashSet();
        var persons = await context.Persons.AsNoTracking().OrderBy(p => p.Id)
            .Select(p => new { p.Id, p.HouseholdId, p.FirstName, p.LastName, p.MembershipStatusId })
            .ToListAsync(cancellationToken);
        var types = await context.CircumstanceTypes.AsNoTracking().IncludingDeleted().ToDictionaryAsync(t => t.Id, cancellationToken);
        var flags = now.IsAdmin
            ? (await context.ImportFlags.AsNoTracking().Where(f => f.ClearedAt == null).OrderBy(f => f.Id)
                .Select(f => new { f.PersonId, f.Description }).ToListAsync(cancellationToken))
                .GroupBy(f => f.PersonId).ToDictionary(g => g.Key, g => string.Join("; ", g.Select(f => f.Description)))
            : [];
        var teams = await context.Teams.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Select(t => new DirectoryTeam(t.Id, t.Name)).ToListAsync(cancellationToken);
        var teamIdsByCaregiver = snapshot.Teams
            .SelectMany(t => t.CaregiverIds.Select(personId => (personId, teamId: t.Id)))
            .ToLookup(x => x.personId, x => x.teamId);
        // A type is offered as a filter by the Role alone: a Person's Team never widens it, so that filtering cannot
        // disclose what a label hides.
        var roleAlone = scope.ForRoleAlone();
        var offered = types.Values.Where(t => !t.IsDeleted).OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Where(t => roleAlone.Circumstance(t.Id, t.Name, t.IsSensitive) is { IsReplacement: false })
            .Select(t => new DirectoryCircumstanceType(t.Id, t.Name)).ToList();
        var circumstancesByPerson = snapshot.Circumstances
            .Where(c => CareIndex.InForce(c, today))
            .OrderBy(c => c.StartDate).ThenBy(c => c.Id)
            .ToLookup(c => c.PersonId);

        DirectoryPerson Build(int id, int householdId, string firstName, string lastName, int statusId)
        {
            // Hiding the Circumstance field hides every Circumstance; Sensitive then applies to those that remain.
            var personAccess = scope.For(id);
            var circumstances = new List<DirectoryCircumstance>();
            var upForReview = false;
            foreach (var circumstance in circumstancesByPerson[id])
            {
                var type = types[circumstance.CircumstanceTypeId];
                if (personAccess.Circumstance(type.Id, type.Name, type.IsSensitive) is not { } item)
                {
                    continue;
                }

                var review = reviews.GetValueOrDefault(circumstance.Id);
                upForReview |= review is not null;
                circumstances.Add(new DirectoryCircumstance(item.Id, item.Label, item.IsReplacement, review?.ReviewDate, review is not null && review.ReviewDate < today));
            }

            return new DirectoryPerson(
                id, householdId, CareListWording.FullName(firstName, lastName), statusId, activeStatusIds.Contains(statusId),
                matchingSearch is null || matchingSearch.Contains(id), worst.TryGetValue(id, out var state) ? state : null,
                uncovered.Contains(id), upForReview, flags.GetValueOrDefault(id), circumstances, teamIdsByCaregiver[id].Order().ToList());
        }

        return new PeopleDirectory(
            now.IsAdmin,
            households,
            persons.Select(p => Build(p.Id, p.HouseholdId, p.FirstName, p.LastName, p.MembershipStatusId)).ToList(),
            statuses,
            offered,
            teams);
    }
}
