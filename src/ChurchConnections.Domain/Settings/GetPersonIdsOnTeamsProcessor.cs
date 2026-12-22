using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Finds the Persons on a set of Teams. See <see cref="IGetPersonIdsOnTeamsProcessor"/>.</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetPersonIdsOnTeamsProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetPersonIdsOnTeamsProcessor
{
    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetAsync(IReadOnlyCollection<int> teamIds, CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var found = new HashSet<int>();

        // A Person with an open Need on the Team: not closed by hand and not satisfied by a completed Connection.
        var withOpenNeed = await context.Needs
            .Where(n => teamIds.Contains(n.TeamId) && n.ClosedOn == null)
            .Where(n => !context.Connections.Any(c => c.NeedId == n.Id && c.Outcome == Outcome.Completed))
            .Select(n => n.PersonId)
            .ToListAsync(cancellationToken);
        found.UnionWith(withOpenNeed);

        var rules = await context.Rules
            .Where(r => teamIds.Contains(r.TeamId))
            .Select(r => new
            {
                r.Unit,
                StatusIds = r.CoveredMembershipStatuses.Select(s => s.MembershipStatusId).ToList(),
                TypeIds = r.CoveredCircumstanceTypes.Select(t => t.CircumstanceTypeId).ToList(),
            })
            .ToListAsync(cancellationToken);
        if (rules.Count == 0)
        {
            return found;
        }

        var persons = await context.Persons
            .Select(p => new
            {
                p.Id,
                p.HouseholdId,
                p.MembershipStatusId,
                InForceTypeIds = context.Circumstances
                    .Where(c => c.PersonId == p.Id && c.EndDate == null)
                    .Select(c => c.CircumstanceTypeId)
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        foreach (var rule in rules)
        {
            var covered = persons
                .Where(p => rule.StatusIds.Contains(p.MembershipStatusId)
                    && (rule.TypeIds.Count == 0 || p.InForceTypeIds.Any(rule.TypeIds.Contains)))
                .ToList();
            found.UnionWith(covered.Select(p => p.Id));

            if (rule.Unit == Unit.Household)
            {
                // A Household is covered when any of its Persons is, and then all of its Persons are on the Team.
                var households = covered.Select(p => p.HouseholdId).ToHashSet();
                found.UnionWith(persons.Where(p => households.Contains(p.HouseholdId)).Select(p => p.Id));
            }
        }

        return found;
    }
}
