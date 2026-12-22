using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The one way a Rule's names and parts are read from the database for wording, so a Rule's sentence is composed from the same
/// facts whichever page asks (<see cref="RuleSentences"/>). Retired lookups and Rules are read too, so a Rule that names one
/// still reads as a sentence.
/// </summary>
internal static class RuleLookupsLoader
{
    /// <summary>Loads every name a Rule sentence can use.</summary>
    /// <param name="context">The context for the current church.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The names.</returns>
    public static async Task<RuleLookups> LoadAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var statuses = await context.MembershipStatuses.AsNoTracking().IncludingDeleted()
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
            .Select(s => new RuleLookup(s.Id, s.Name, false, s.IsDeleted, s.IsInNewRule)).ToListAsync(cancellationToken);
        var circumstances = await context.CircumstanceTypes.AsNoTracking().IncludingDeleted()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Select(t => new RuleLookup(t.Id, t.Name, t.IsSensitive, t.IsDeleted)).ToListAsync(cancellationToken);
        var kinds = await context.Kinds.AsNoTracking().IncludingDeleted()
            .OrderBy(k => k.SortOrder).ThenBy(k => k.Id)
            .Select(k => new RuleLookup(k.Id, k.Name, false, k.IsDeleted, k.IsDefault)).ToListAsync(cancellationToken);
        var reasons = await context.Reasons.AsNoTracking().IncludingDeleted()
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .Select(r => new RuleLookup(r.Id, r.Name, r.IsSensitive, r.IsDeleted)).ToListAsync(cancellationToken);
        var teams = await context.Teams.AsNoTracking().IncludingDeleted()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Select(t => new RuleLookup(t.Id, t.Name, false, t.IsDeleted)).ToListAsync(cancellationToken);
        var persons = await context.Persons.AsNoTracking().IncludingDeleted()
            .Select(p => new { p.Id, p.FirstName, p.LastName }).ToListAsync(cancellationToken);
        var households = await context.Households.AsNoTracking().IncludingDeleted()
            .Select(h => new { h.Id, h.Name }).ToListAsync(cancellationToken);

        return new RuleLookups(
            statuses, circumstances, kinds, reasons, teams,
            persons.ToDictionary(p => p.Id, p => new RulePersonName(p.FirstName, p.LastName)),
            households.ToDictionary(h => h.Id, h => h.Name));
    }

    /// <summary>Reads every Rule, retired ones included, with the parts a sentence names, in identifier order.</summary>
    /// <param name="context">The context for the current church.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The Rules.</returns>
    public static async Task<List<Rule>> RulesWithPartsAsync(ChurchConnectionsContext context, CancellationToken cancellationToken) =>
        await context.Rules.AsNoTracking().IncludingDeleted()
            .Include(r => r.AcceptedKinds).Include(r => r.AcceptedReasons)
            .Include(r => r.CoveredMembershipStatuses).Include(r => r.CoveredCircumstanceTypes)
            .AsSplitQuery()
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);

    /// <summary>Makes the draft a sentence is composed from out of a Rule read with <see cref="RulesWithPartsAsync"/>.</summary>
    /// <param name="r">The Rule.</param>
    /// <returns>The draft.</returns>
    public static RuleDraft DraftOf(Rule r) => new(
        r.Id, r.Name, r.TeamId, r.Unit,
        r.CoveredMembershipStatuses.Select(j => j.MembershipStatusId).Order().ToList(),
        r.CoveredCircumstanceTypes.Select(j => j.CircumstanceTypeId).Order().ToList(),
        r.AcceptedKinds.Select(j => j.KindId).Order().ToList(),
        r.AcceptedReasons.Select(j => j.ReasonId).Order().ToList(),
        r.Continuity, r.IntervalDays);
}
