using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Loads the current church's data for the rules module in one pass, using the context's own filters: the church
/// filter limits it to the current church, and the deleted filter leaves out deleted Rules, Connections, Standing
/// assignments and Assignments. Persons are loaded with the deleted ones, marked <c>IsDeleted</c>, because a Connection's
/// history still involves them. A Connection still carries the Kind and Reason it used, deleted or not.
/// </summary>
/// <remarks>The implementation of <see cref="ILoadCareSnapshotProcessor"/>.</remarks>
public sealed class LoadCareSnapshotProcessor : ILoadCareSnapshotProcessor
{
    private readonly IDbContextFactory<ChurchConnectionsContext> contextFactory;

    /// <summary>Creates the Processor.</summary>
    /// <param name="contextFactory">Makes the context each load uses.</param>
    public LoadCareSnapshotProcessor(IDbContextFactory<ChurchConnectionsContext> contextFactory) => this.contextFactory = contextFactory;

    /// <inheritdoc />
    public async Task<LoadedCare> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var rules = await context.Rules.AsNoTracking()
            .Include(r => r.AcceptedKinds).Include(r => r.AcceptedReasons)
            .Include(r => r.CoveredMembershipStatuses).Include(r => r.CoveredCircumstanceTypes)
            .AsSplitQuery()
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);
        // Deleted Persons are loaded too, and marked, so a completed Connection with a Visitee who has since been deleted still
        // counts for the Household. The module never lists a deleted Person as someone to visit.
        var persons = await context.Persons.IncludingDeleted().AsNoTracking().OrderBy(p => p.Id).ToListAsync(cancellationToken);
        var statuses = await context.MembershipStatuses.AsNoTracking().OrderBy(s => s.Id).ToListAsync(cancellationToken);
        var circumstances = await context.Circumstances.AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);
        var teams = await context.Teams.AsNoTracking()
            .Include(t => t.Caregivers.Where(c => !c.IsDeleted))
            .AsSplitQuery()
            .OrderBy(t => t.Id)
            .ToListAsync(cancellationToken);
        var connections = await context.Connections.AsNoTracking().Include(c => c.Visitees).AsSplitQuery().OrderBy(c => c.Id).ToListAsync(cancellationToken);
        var needs = await context.Needs.AsNoTracking().OrderBy(n => n.Id).ToListAsync(cancellationToken);
        var standing = await context.StandingAssignments.AsNoTracking().OrderBy(s => s.Id).ToListAsync(cancellationToken);
        var assignments = await context.Assignments.AsNoTracking().OrderBy(a => a.Id).ToListAsync(cancellationToken);
        var preferences = await context.Preferences.AsNoTracking().OrderBy(p => p.PersonId).ToListAsync(cancellationToken);
        var fineTuning = await context.Churches.AsNoTracking()
            .Where(c => c.Id == context.CurrentChurchId)
            .Select(c => c.FineTuning)
            .SingleAsync(cancellationToken);

        var snapshot = new CareSnapshot
        {
            Rules = rules.Select(r => new RuleInput(
                r.Id, r.TeamId, r.Unit, r.Continuity, r.IntervalDays, r.TookEffectOn,
                r.AcceptedKinds.Select(k => k.KindId).ToHashSet(),
                r.AcceptedReasons.Select(k => k.ReasonId).ToHashSet(),
                r.CoveredMembershipStatuses.Select(k => k.MembershipStatusId).ToHashSet(),
                r.CoveredCircumstanceTypes.Select(k => k.CircumstanceTypeId).ToHashSet())).ToList(),
            Persons = persons.Select(p => new PersonInput(p.Id, p.HouseholdId, p.MembershipStatusId, p.MembershipStatusSetOn, p.IsDeleted)).ToList(),
            MembershipStatuses = statuses.Select(s => new MembershipStatusInput(s.Id, s.CountsAsActive)).ToList(),
            Circumstances = circumstances.Select(c => new CircumstanceInput(c.Id, c.PersonId, c.CircumstanceTypeId, c.StartDate, c.ReviewDate, c.EndDate)).ToList(),
            Teams = teams.Select(t => new TeamInput(t.Id, t.Type, t.Caregivers.OrderBy(c => c.Position).ThenBy(c => c.Id).Select(c => c.PersonId).ToList())).ToList(),
            Connections = connections.Select(c => new ConnectionInput(
                c.Id, c.Date, c.CaregiverId, c.KindId, c.ReasonId, c.Outcome, c.TeamId, c.NeedId,
                c.Visitees.Select(v => v.PersonId).Order().ToList())).ToList(),
            Needs = needs.Select(n => new NeedInput(n.Id, n.PersonId, n.TeamId, n.ReasonId, n.RaisedOn, n.ClosedOn)).ToList(),
            StandingAssignments = standing.Select(s => new StandingAssignmentInput(s.Id, s.TeamId, s.CaregiverId, s.HouseholdId, s.PersonId)).ToList(),
            Assignments = assignments.Select(a => new AssignmentInput(a.Id, a.CaregiverId, a.RuleId, a.PersonId, a.HouseholdId, a.NeedId, a.MadeOn)).ToList(),
            Preferences = preferences.Select(p => new PreferenceInput(p.PersonId, p.Kind, p.NamedCaregiverId)).ToList(),
        };

        return new LoadedCare(snapshot, fineTuning);
    }
}
