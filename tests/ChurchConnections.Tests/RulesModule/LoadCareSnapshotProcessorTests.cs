using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.RulesModule;

public class LoadCareSnapshotProcessorTests : DatabaseTest
{
    private LoadCareSnapshotProcessor ProcessorFor(TestChurch church) => new(new TestContextFactory(this, church.Id, church.AdminLoginId));

    [Fact]
    public async Task It_returns_only_the_current_churchs_data()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        var firstPerson = await first.AddPersonAsync("Ada", "Example");
        await second.AddPersonAsync("Ben", "Sample");

        var loaded = await ProcessorFor(first).LoadAsync();

        Assert.Equal([firstPerson], loaded.Snapshot.Persons.Select(p => p.Id).ToArray());
        Assert.NotEmpty(loaded.Snapshot.Rules);
        Assert.Equal(RuleCountOf(first), loaded.Snapshot.Rules.Count);
        Assert.Empty(loaded.Snapshot.Needs);
    }

    private static int RuleCountOf(TestChurch church)
    {
        using var context = church.Context();
        return context.Rules.Count();
    }

    [Fact]
    public async Task It_carries_the_dates_the_need_link_and_each_needs_team_reason_and_manual_close()
    {
        var church = await NewChurchAsync();
        var carer = await church.AddPersonAsync("Cora", "Example");
        var person = await church.AddPersonAsync("Dan", "Example");
        var team = await church.AddTeamAsync("Invented Team", TeamType.Committee, carer);
        var reason = await church.ReasonIdAsync("We Care");
        int needId;
        await using (var context = church.Context())
        {
            var need = new Need { PersonId = person, TeamId = team, ReasonId = reason, Text = "Meal", RaisedOn = new DateOnly(2026, 12, 1), ClosedOn = new DateOnly(2026, 12, 10), ClosedByLoginId = church.AdminLoginId, RaisedByLoginId = church.AdminLoginId };
            context.Needs.Add(need);
            await context.SaveChangesAsync();
            needId = need.Id;
        }

        var connectionId = await church.AddConnectionAsync(carer, team, new DateOnly(2026, 12, 5), person);
        await using (var context = church.Context())
        {
            var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);
            connection.NeedId = needId;
            await context.SaveChangesAsync();
        }

        var snapshot = (await ProcessorFor(church).LoadAsync()).Snapshot;

        var loadedNeed = Assert.Single(snapshot.Needs);
        Assert.Equal(new NeedInput(needId, person, team, reason, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 10)), loadedNeed);
        Assert.Equal(needId, snapshot.Connections.Single().NeedId);
        Assert.Equal(new DateOnly(2020, 1, 1), snapshot.Persons.Single(p => p.Id == person).MembershipStatusSetOn);
        Assert.All(snapshot.Rules, rule => Assert.Equal(new DateOnly(2026, 12, 20), rule.TookEffectOn));
        Assert.Equal([carer], snapshot.Teams.Single(t => t.Id == team).CaregiverIds);
        Assert.Contains(snapshot.MembershipStatuses, s => s.CountsAsActive);
    }

    [Fact]
    public async Task It_leaves_out_what_is_deleted_and_still_carries_a_deleted_kind_on_a_connection_that_used_it()
    {
        var church = await NewChurchAsync();
        var carer = await church.AddPersonAsync("Cora", "Example");
        var kept = await church.AddPersonAsync("Dan", "Example");
        var removed = await church.AddPersonAsync("Eve", "Example");
        var team = await church.AddTeamAsync("Invented Team", TeamType.Committee, carer);
        var keptConnection = await church.AddConnectionAsync(carer, team, new DateOnly(2026, 12, 5), kept);
        var removedConnection = await church.AddConnectionAsync(carer, team, new DateOnly(2026, 12, 6), kept);
        var kindId = await church.KindIdAsync("Visit");
        var ruleId = await church.RuleIdAsync((await RuleNamesAsync(church)).First());

        await using (var context = church.Context())
        {
            context.Persons.Single(p => p.Id == removed).IsDeleted = true;
            context.Connections.Single(c => c.Id == removedConnection).IsDeleted = true;
            context.Rules.Single(r => r.Id == ruleId).IsDeleted = true;
            context.Kinds.Single(k => k.Id == kindId).IsDeleted = true;
            context.StandingAssignments.AddRange(
                new StandingAssignment { TeamId = team, CaregiverId = carer, HouseholdId = (await HouseholdOf(church, kept)), BeganOn = new DateOnly(2026, 1, 1), IsDeleted = true },
                new StandingAssignment { TeamId = team, CaregiverId = carer, HouseholdId = (await HouseholdOf(church, removed)), BeganOn = new DateOnly(2026, 1, 1) });
            await context.SaveChangesAsync();
        }

        var snapshot = (await ProcessorFor(church).LoadAsync()).Snapshot;

        Assert.True(snapshot.Persons.Single(p => p.Id == removed).IsDeleted);
        Assert.Equal([keptConnection], snapshot.Connections.Select(c => c.Id).ToArray());
        Assert.Equal(kindId, snapshot.Connections.Single().KindId);
        Assert.DoesNotContain(snapshot.Rules, r => r.Id == ruleId);
        var standing = Assert.Single(snapshot.StandingAssignments);
        Assert.False(standing.IsDeleted);
    }

    private static async Task<List<string>> RuleNamesAsync(TestChurch church)
    {
        await using var context = church.Context();
        return await context.Rules.OrderBy(r => r.Id).Select(r => r.Name).ToListAsync();
    }

    private static async Task<int> HouseholdOf(TestChurch church, int personId)
    {
        await using var context = church.Context();
        return await context.Persons.Where(p => p.Id == personId).Select(p => p.HouseholdId).SingleAsync();
    }

    [Fact]
    public async Task It_returns_the_churchs_fine_tuning_values()
    {
        var church = await NewChurchAsync();
        await using (var context = church.Context())
        {
            var row = await context.Churches.SingleAsync(c => c.Id == church.Id);
            row.FineTuning = FineTuningValues.Defaults with { DueSoonSharePercent = 50 };
            await context.SaveChangesAsync();
        }

        var loaded = await ProcessorFor(church).LoadAsync();

        Assert.Equal(50, loaded.FineTuning.DueSoonSharePercent);
    }
}

public class LoadCareSnapshotFromInventedChurchTests : DatabaseTest
{
    protected override DatabaseTemplate Template => DatabaseTemplate.InventedChurch;

    [Fact]
    public async Task The_invented_dataset_yields_a_row_in_each_rank_an_uncovered_person_and_different_states_under_two_rules()
    {
        int churchId;
        await using (var unscoped = Context(churchId: null))
        {
            churchId = await unscoped.Churches.OrderBy(c => c.Id).Select(c => c.Id).FirstAsync();
        }

        var loaded = await new LoadCareSnapshotProcessor(new TestContextFactory(this, churchId)).LoadAsync();
        var today = PostgresServer.InventedReferenceDate;

        var ranks = loaded.Snapshot.Teams
            .SelectMany(t => TeamCare.Build(loaded.Snapshot, loaded.FineTuning, today, t.Id).Rows)
            .Select(r => r.Rank).Distinct().Order().ToArray();
        Assert.Equal([CareRank.Need, CareRank.Overdue, CareRank.DueSoon, CareRank.Current], ranks);

        Assert.NotEmpty(RuleCoverage.Uncovered(loaded.Snapshot, today));

        // A Person is under a Rule directly or through their Household's Rule.
        var states = RuleStates.GetStates(loaded.Snapshot, loaded.FineTuning, today);
        var householdOf = loaded.Snapshot.Persons.ToDictionary(p => p.Id, p => p.HouseholdId);
        var differing = loaded.Snapshot.Persons.Any(person => states
            .Where(s => s.Subject == CareSubject.OfPerson(person.Id) || s.Subject == CareSubject.OfHousehold(householdOf[person.Id]))
            .Select(s => s.State).Distinct().Count() > 1);
        Assert.True(differing);
    }
}
