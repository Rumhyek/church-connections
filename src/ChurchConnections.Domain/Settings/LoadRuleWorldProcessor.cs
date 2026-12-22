using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Loads the <see cref="RuleWorld"/>. Retired lookups and Rules are read too, so a Rule that names one still reads as a sentence.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="care">Loads the snapshot for the rules module.</param>
/// <param name="time">Says what today is.</param>
public sealed class LoadRuleWorldProcessor(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor care,
    TimeProvider time) : ILoadRuleWorldProcessor
{
    /// <inheritdoc />
    public async Task<RuleWorld> LoadAsync(CancellationToken cancellationToken = default)
    {
        var loaded = await care.LoadAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var statuses = await context.MembershipStatuses.AsNoTracking().IncludingDeleted()
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
            .Select(s => new RuleLookup(s.Id, s.Name, false, s.IsDeleted)).ToListAsync(cancellationToken);
        var circumstances = await context.CircumstanceTypes.AsNoTracking().IncludingDeleted()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Select(t => new RuleLookup(t.Id, t.Name, t.IsSensitive, t.IsDeleted)).ToListAsync(cancellationToken);
        var kinds = await context.Kinds.AsNoTracking().IncludingDeleted()
            .OrderBy(k => k.SortOrder).ThenBy(k => k.Id)
            .Select(k => new RuleLookup(k.Id, k.Name, false, k.IsDeleted)).ToListAsync(cancellationToken);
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

        var rules = await context.Rules.AsNoTracking().IncludingDeleted()
            .Include(r => r.AcceptedKinds).Include(r => r.AcceptedReasons)
            .Include(r => r.CoveredMembershipStatuses).Include(r => r.CoveredCircumstanceTypes)
            .AsSplitQuery()
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);

        var lookups = new RuleLookups(
            statuses, circumstances, kinds, reasons, teams,
            persons.ToDictionary(p => p.Id, p => new RulePersonName(p.FirstName, p.LastName)),
            households.ToDictionary(h => h.Id, h => h.Name));

        var saved = rules.Select(r => new SavedRule(
            new RuleDraft(
                r.Id, r.Name, r.TeamId, r.Unit,
                r.CoveredMembershipStatuses.Select(j => j.MembershipStatusId).Order().ToList(),
                r.CoveredCircumstanceTypes.Select(j => j.CircumstanceTypeId).Order().ToList(),
                r.AcceptedKinds.Select(j => j.KindId).Order().ToList(),
                r.AcceptedReasons.Select(j => j.ReasonId).Order().ToList(),
                r.Continuity, r.IntervalDays),
            r.TookEffectOn,
            r.IsDeleted)).ToList();

        return new RuleWorld(loaded, lookups, saved, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
    }
}
