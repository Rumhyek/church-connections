using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ChurchConnections.Tests.Data;

/// <summary>The database itself refuses data that is not well formed, whatever the code that wrote it.</summary>
public class ConstraintTests : DatabaseTest
{
    private const string ForeignKeyViolation = "23503";
    private const string UniqueViolation = "23505";
    private const string CheckViolation = "23514";
    private static readonly DateOnly Day = new(2026, 12, 1);

    private static async Task RefusedAsync(string sqlState, Func<Task> save)
    {
        var failure = await Assert.ThrowsAsync<DbUpdateException>(save);
        var postgres = Assert.IsType<PostgresException>(failure.GetBaseException());
        Assert.Equal(sqlState, postgres.SqlState);
    }

    private async Task<(TestChurch Church, int Caregiver, int Visitee, int Team)> SmallChurchAsync()
    {
        var church = await NewChurchAsync();
        var caregiver = await church.AddPersonAsync("Ada", "Caregiver");
        var visitee = await church.AddPersonAsync("Bea", "Visitee");
        var team = await church.AddTeamAsync("Visiting Team", TeamType.Committee, caregiver);
        return (church, caregiver, visitee, team);
    }

    private static Connection NewConnection(TestChurch church, int caregiver, int team, int kindId, int reasonId, params int[] visitees) => new()
    {
        Date = Day,
        CaregiverId = caregiver,
        KindId = kindId,
        ReasonId = reasonId,
        Outcome = Outcome.Completed,
        TeamId = team,
        LoggedByLoginId = church.AdminLoginId,
        LoggedAt = DateTimeOffset.UnixEpoch,
        Visitees = visitees.Select(id => new ConnectionVisitee { PersonId = id }).ToList(),
    };

    // People -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_Person_needs_a_Household_and_a_Membership_status()
    {
        var church = await NewChurchAsync();
        var householdId = await church.AddHouseholdAsync("Real");
        var statusId = await church.MembershipStatusIdAsync("Member");
        await using var context = church.Context();
        var sourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync();

        context.Persons.Add(new Person { FirstName = "No", LastName = "Household", SourcePersonId = "X-1", SourceSystemId = sourceSystemId, HouseholdId = 0, MembershipStatusId = statusId });
        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.Persons.Add(new Person { FirstName = "No", LastName = "Status", SourcePersonId = "X-2", SourceSystemId = sourceSystemId, HouseholdId = householdId, MembershipStatusId = 0 });
        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_Household_may_hold_a_single_Person()
    {
        var church = await NewChurchAsync();

        var personId = await church.AddPersonAsync("Ada", "Alone");

        await using var context = church.Context();
        Assert.Equal(1, await context.Persons.Where(p => p.Id == personId).Select(p => p.Household!.Persons.Count).SingleAsync());
    }

    [Fact]
    public async Task Two_Persons_in_one_church_cannot_share_a_Source_system_person_ID_but_two_churches_can()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        async Task AddWithSourceIdAsync(TestChurch church, string sourceId)
        {
            var householdId = await church.AddHouseholdAsync("Shared");
            var statusId = await church.MembershipStatusIdAsync("Member");
            await using var context = church.Context();
            context.Persons.Add(new Person
            {
                FirstName = "Ada", LastName = "Shared", SourcePersonId = sourceId, HouseholdId = householdId, MembershipStatusId = statusId,
                SourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync(),
            });
            await context.SaveChangesAsync();
        }

        await AddWithSourceIdAsync(first, "SRC-100");
        await AddWithSourceIdAsync(second, "SRC-100");

        await RefusedAsync(UniqueViolation, () => AddWithSourceIdAsync(first, "SRC-100"));
    }

    [Fact]
    public async Task A_Preference_of_kind_Named_Caregiver_needs_its_Caregiver_and_no_other_kind_has_one()
    {
        var (church, caregiver, visitee, _) = await SmallChurchAsync();
        await using var context = church.Context();

        context.Preferences.Add(new Preference { PersonId = visitee, Kind = PreferenceKind.NamedCaregiver });
        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.Preferences.Add(new Preference { PersonId = visitee, Kind = PreferenceKind.DifferentPeople, NamedCaregiverId = caregiver });
        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.Preferences.Add(new Preference { PersonId = visitee, Kind = PreferenceKind.NamedCaregiver, NamedCaregiverId = caregiver });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task A_Person_has_at_most_one_Preference()
    {
        var (church, _, visitee, _) = await SmallChurchAsync();
        await using var context = church.Context();
        context.Preferences.Add(new Preference { PersonId = visitee, Kind = PreferenceKind.FamiliarCaregiver });
        await context.SaveChangesAsync();
        await using var again = church.Context();

        again.Preferences.Add(new Preference { PersonId = visitee, Kind = PreferenceKind.DifferentPeople });

        await RefusedAsync(UniqueViolation, () => again.SaveChangesAsync());
    }

    // Teams ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_Teams_Coordinator_must_be_one_of_that_Teams_Caregivers()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        await using var context = church.Context();
        var row = await context.Teams.SingleAsync(t => t.Id == team);

        row.CoordinatorId = visitee;

        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
        Assert.NotEqual(caregiver, visitee);
    }

    [Fact]
    public async Task One_Person_can_coordinate_two_Teams_and_a_Team_has_one_Coordinator_column()
    {
        var (church, caregiver, _, first) = await SmallChurchAsync();

        var second = await church.AddTeamAsync("Second Team", TeamType.Standing, caregiver);

        await using var context = church.Context();
        var coordinated = await context.Teams.Where(t => t.CoordinatorId == caregiver).Select(t => t.Id).ToListAsync();
        Assert.Equal([first, second], coordinated.Order());
    }

    [Fact]
    public async Task A_Team_may_have_no_Coordinator_until_it_has_Caregivers()
    {
        var church = await NewChurchAsync();

        await using var context = church.Context();
        Assert.Equal(3, await context.Teams.CountAsync(t => t.CoordinatorId == null));
    }

    [Fact]
    public async Task A_Standing_assignments_Caregiver_must_be_on_its_Team()
    {
        var (church, _, visitee, team) = await SmallChurchAsync();
        await using var context = church.Context();
        var householdId = await context.Persons.Where(p => p.Id == visitee).Select(p => p.HouseholdId).SingleAsync();

        context.StandingAssignments.Add(new StandingAssignment { TeamId = team, CaregiverId = visitee, HouseholdId = householdId, BeganOn = Day });

        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_Standing_assignment_has_a_Household_or_a_Person_and_not_both()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        await using var context = church.Context();
        var householdId = await context.Persons.Where(p => p.Id == visitee).Select(p => p.HouseholdId).SingleAsync();

        context.StandingAssignments.Add(new StandingAssignment { TeamId = team, CaregiverId = caregiver, BeganOn = Day });
        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = team, CaregiverId = caregiver, HouseholdId = householdId, PersonId = visitee, BeganOn = Day });
        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = team, CaregiverId = caregiver, PersonId = visitee, BeganOn = Day });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task A_Household_has_at_most_one_open_Standing_assignment_on_a_Team()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        await using var context = church.Context();
        var householdId = await context.Persons.Where(p => p.Id == visitee).Select(p => p.HouseholdId).SingleAsync();
        var first = new StandingAssignment { TeamId = team, CaregiverId = caregiver, HouseholdId = householdId, BeganOn = Day };
        context.StandingAssignments.Add(first);
        await context.SaveChangesAsync();

        context.StandingAssignments.Add(new StandingAssignment { TeamId = team, CaregiverId = caregiver, HouseholdId = householdId, BeganOn = Day });
        await RefusedAsync(UniqueViolation, () => context.SaveChangesAsync());

        // A replaced one does not count: the Household can be given again once the first is ended.
        context.ChangeTracker.Clear();
        context.StandingAssignments.Attach(first).Entity.IsDeleted = true;
        await context.SaveChangesAsync();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = team, CaregiverId = caregiver, HouseholdId = householdId, BeganOn = Day });
        await context.SaveChangesAsync();
    }

    // Connections ------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_Connection_needs_a_Visitee()
    {
        var (church, caregiver, _, team) = await SmallChurchAsync();
        var kindId = await church.KindIdAsync("Visit");
        var reasonId = await church.ReasonIdAsync("We Care");
        await using var context = church.Context();

        context.Connections.Add(NewConnection(church, caregiver, team, kindId, reasonId));

        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task The_last_Visitee_cannot_be_removed_from_a_Connection_but_one_of_two_can()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var another = await church.AddPersonAsync("Cy", "Another");
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee, another);

        await using (var context = church.Context())
        {
            context.ConnectionVisitees.Remove(await context.ConnectionVisitees.SingleAsync(v => v.ConnectionId == connectionId && v.PersonId == another));
            await context.SaveChangesAsync();
        }

        await using (var context = church.Context())
        {
            context.ConnectionVisitees.Remove(await context.ConnectionVisitees.SingleAsync(v => v.ConnectionId == connectionId));
            await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public async Task Mood_faces_outside_1_to_5_are_refused(int face)
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        await using var context = church.Context();

        (await context.Connections.SingleAsync(c => c.Id == connectionId)).ArrivalFace = face;

        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Mood_faces_from_1_to_5_or_none_are_accepted()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        await using var context = church.Context();
        var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);

        connection.ArrivalFace = 1;
        connection.DepartureFace = 5;
        await context.SaveChangesAsync();

        connection.ArrivalFace = null;
        connection.DepartureFace = null;
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task A_Connection_needs_a_Team()
    {
        var (church, caregiver, visitee, _) = await SmallChurchAsync();
        var kindId = await church.KindIdAsync("Visit");
        var reasonId = await church.ReasonIdAsync("We Care");
        await using var context = church.Context();

        context.Connections.Add(NewConnection(church, caregiver, 0, kindId, reasonId, visitee));

        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_Need_needs_a_Team_and_a_Reason()
    {
        var (church, _, visitee, team) = await SmallChurchAsync();
        var reasonId = await church.ReasonIdAsync("Need");
        await using var context = church.Context();

        context.Needs.Add(new Need { PersonId = visitee, TeamId = 987654, ReasonId = reasonId, Text = "Meals", RaisedOn = Day, RaisedByLoginId = church.AdminLoginId });
        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.Needs.Add(new Need { PersonId = visitee, TeamId = team, ReasonId = 987654, Text = "Meals", RaisedOn = Day, RaisedByLoginId = church.AdminLoginId });
        await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_Connection_logged_from_a_Need_carries_that_Needs_Team_and_the_Need_is_found_from_it()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var otherTeam = await church.AddTeamAsync("Other Team", TeamType.Committee, caregiver);
        var kindId = await church.KindIdAsync("Visit");
        var reasonId = await church.ReasonIdAsync("Need");
        int needId;
        await using (var context = church.Context())
        {
            var need = new Need { PersonId = visitee, TeamId = team, ReasonId = reasonId, Text = "Meals", RaisedOn = Day, RaisedByLoginId = church.AdminLoginId };
            context.Needs.Add(need);
            await context.SaveChangesAsync();
            needId = need.Id;
        }

        await using (var context = church.Context())
        {
            var wrongTeam = NewConnection(church, caregiver, otherTeam, kindId, reasonId, visitee);
            wrongTeam.NeedId = needId;
            context.Connections.Add(wrongTeam);
            await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
        }

        await using (var context = church.Context())
        {
            var fromNeed = NewConnection(church, caregiver, team, kindId, reasonId, visitee);
            fromNeed.NeedId = needId;
            var plain = NewConnection(church, caregiver, otherTeam, kindId, reasonId, visitee);
            context.Connections.AddRange(fromNeed, plain);
            await context.SaveChangesAsync();
        }

        await using var read = church.Context();
        var connections = await read.Connections.Include(c => c.Need).OrderBy(c => c.Id).ToListAsync();
        Assert.Equal(needId, connections[0].Need!.Id);
        Assert.Null(connections[1].NeedId);
        Assert.Null(connections[1].Need);
        Assert.Equal(needId, (await read.Needs.SingleAsync()).Id);
    }

    [Fact]
    public async Task A_Needs_manual_close_records_the_day_and_the_Login_together()
    {
        var (church, _, visitee, team) = await SmallChurchAsync();
        var reasonId = await church.ReasonIdAsync("Need");
        await using var context = church.Context();
        var need = new Need { PersonId = visitee, TeamId = team, ReasonId = reasonId, Text = "Meals", RaisedOn = Day, RaisedByLoginId = church.AdminLoginId, ClosedOn = Day };
        context.Needs.Add(need);

        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());

        need.ClosedByLoginId = church.AdminLoginId;
        await context.SaveChangesAsync();
    }

    // Enums ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_value_the_enum_does_not_define_is_refused_by_the_database()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        var ruleId = await church.RuleIdAsync("Weekly hospital visit");

        async Task ExpectRefusedAsync(Action<ChurchConnectionsContext> change)
        {
            await using var context = church.Context();
            change(context);
            await RefusedAsync(ForeignKeyViolation, () => context.SaveChangesAsync());
        }

        await ExpectRefusedAsync(context => context.Connections.Single(c => c.Id == connectionId).Outcome = (Outcome)99);
        await ExpectRefusedAsync(context => context.Rules.Single(r => r.Id == ruleId).Continuity = (Continuity)99);
        await ExpectRefusedAsync(context => context.Rules.Single(r => r.Id == ruleId).Unit = (Unit)99);
        await ExpectRefusedAsync(context => context.Teams.Single(t => t.Id == team).Type = (TeamType)99);
        await ExpectRefusedAsync(context => context.Kinds.First().Picture = (KindPicture)99);
        await ExpectRefusedAsync(context => context.Kinds.First().Color = (KindColor)99);
    }

    // Rules ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_Rule_needs_at_least_one_accepted_Kind_and_one_covered_Membership_status()
    {
        var church = await NewChurchAsync();
        var teamId = await church.TeamIdAsync("Elders");
        var kindId = await church.KindIdAsync("Visit");
        var statusId = await church.MembershipStatusIdAsync("Member");
        await using var context = church.Context();

        context.Rules.Add(new Rule
        {
            Name = "No kinds", TeamId = teamId, Unit = Unit.Person, Continuity = Continuity.Any, IntervalDays = 30,
            CoveredMembershipStatuses = [new RuleCoveredMembershipStatus { MembershipStatusId = statusId }],
        });
        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());

        context.ChangeTracker.Clear();
        context.Rules.Add(new Rule
        {
            Name = "No statuses", TeamId = teamId, Unit = Unit.Person, Continuity = Continuity.Any, IntervalDays = 30,
            AcceptedKinds = [new RuleAcceptedKind { KindId = kindId }],
        });
        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_Rule_cannot_have_two_Coverage_counts_for_the_same_month_and_a_church_cannot_have_two_Uncovered_counts()
    {
        var church = await NewChurchAsync();
        var ruleId = await church.RuleIdAsync("Weekly hospital visit");
        var month = new DateOnly(2026, 11, 1);
        await using (var context = church.Context())
        {
            context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = ruleId, Month = month, CoveredCount = 5, CurrentCount = 3 });
            context.UncoveredCounts.Add(new UncoveredCount { Month = month, Count = 2 });
            await context.SaveChangesAsync();
        }

        await using (var context = church.Context())
        {
            context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = ruleId, Month = month, CoveredCount = 6, CurrentCount = 3 });
            await RefusedAsync(UniqueViolation, () => context.SaveChangesAsync());
        }

        await using (var context = church.Context())
        {
            context.UncoveredCounts.Add(new UncoveredCount { Month = month, Count = 9 });
            await RefusedAsync(UniqueViolation, () => context.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Counts_for_a_retired_Rule_are_still_read_by_a_history_read_and_another_churchs_counts_never_are()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        var firstRule = await first.RuleIdAsync("Weekly hospital visit");
        var secondRule = await second.RuleIdAsync("Weekly hospital visit");
        var month = new DateOnly(2026, 11, 1);
        await using (var context = first.Context())
        {
            context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = firstRule, Month = month, CoveredCount = 5, CurrentCount = 3 });
            (await context.Rules.SingleAsync(r => r.Id == firstRule)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        await using (var context = second.Context())
        {
            context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = secondRule, Month = month, CoveredCount = 8, CurrentCount = 8 });
            await context.SaveChangesAsync();
        }

        await using var read = first.Context();
        var counts = await read.RuleCoverageCounts.IncludingDeleted().Include(c => c.Rule).ToListAsync();

        var count = Assert.Single(counts);
        Assert.Equal(5, count.CoveredCount);
        Assert.True(count.Rule!.IsDeleted);
    }

    [Fact]
    public async Task A_Coverage_count_never_has_more_Current_than_covered()
    {
        var church = await NewChurchAsync();
        var ruleId = await church.RuleIdAsync("Weekly hospital visit");
        await using var context = church.Context();

        context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = ruleId, Month = new DateOnly(2026, 11, 1), CoveredCount = 2, CurrentCount = 3 });

        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());
    }

    // Settings ---------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_Fine_tuning_value_outside_its_range_is_refused_with_a_message_and_never_adjusted()
    {
        var church = await NewChurchAsync();
        await using var context = church.Context();
        var row = await context.Churches.SingleAsync(c => c.Id == church.Id);

        row.FineTuning = row.FineTuning with { SmallSetMostCaregivers = 7 };

        var refusal = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => context.SaveChangesAsync());
        Assert.Contains("from 2 Caregivers to 6 Caregivers", refusal.Message);
        await using var read = church.Context();
        Assert.Equal(3, (await read.Churches.SingleAsync(c => c.Id == church.Id)).FineTuning.SmallSetMostCaregivers);
    }

    [Fact]
    public async Task The_database_repeats_the_Fine_tuning_limits_for_a_write_that_bypasses_the_context()
    {
        var church = await NewChurchAsync();
        await using var context = church.Context();

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(
            "UPDATE \"Churches\" SET \"FineTuning_SmallSetMostCaregivers\" = 7"));
        Assert.Equal(CheckViolation, refusal.SqlState);

        refusal = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(
            "UPDATE \"Churches\" SET \"FineTuning_DueSoonFewestDays\" = 14, \"FineTuning_DueSoonMostDays\" = 10"));
        Assert.Equal(CheckViolation, refusal.SqlState);
    }

    [Fact]
    public async Task Fine_tuning_accepts_each_limit_and_equal_fewest_and_most_days()
    {
        var church = await NewChurchAsync();
        await using var context = church.Context();
        var row = await context.Churches.SingleAsync(c => c.Id == church.Id);

        row.FineTuning = row.FineTuning with { DueSoonSharePercent = 5, DueSoonFewestDays = 7, DueSoonMostDays = 7, SmallSetMostCaregivers = 6, InsightsLittleLatePercent = 200 };
        await context.SaveChangesAsync();
        row.FineTuning = row.FineTuning with { DueSoonSharePercent = 50, DueSoonFewestDays = 0, DueSoonMostDays = 90, SmallSetMostCaregivers = 2, InsightsLittleLatePercent = 10 };
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task The_Timeline_length_is_one_of_6_12_18_or_24_months()
    {
        var church = await NewChurchAsync();
        await using var context = church.Context();
        var row = await context.Churches.SingleAsync(c => c.Id == church.Id);

        row.TimelineMonths = 18;
        await context.SaveChangesAsync();
        row.TimelineMonths = 10;

        await RefusedAsync(CheckViolation, () => context.SaveChangesAsync());
    }

    // Migrations -------------------------------------------------------------------------------------------------

    [Fact]
    public async Task The_model_has_no_changes_a_migration_does_not_cover()
    {
        await using var context = Context(churchId: null);

        Assert.False(context.Database.HasPendingModelChanges(), "The model changed since the last migration: add a migration (see docs/architecture.md).");
        await Task.CompletedTask;
    }
}
