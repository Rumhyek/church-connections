using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

public class TeamCareTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static TeamCareList Build(Scenario scenario, int teamId = 1, FineTuningValues? tuning = null) =>
        TeamCare.Build(scenario.Build(), tuning ?? FineTuningValues.Defaults, Today, teamId);

    private static string[] Keys(TeamCareList list) => list.Rows.Select(r => r.Key).ToArray();

    [Fact]
    public void Needs_come_before_overdue_overdue_before_due_soon_and_due_soon_before_current()
    {
        var scenario = new Scenario().Person(1).Person(2).Person(3).Person(4, statusSetOn: Today).Rule(1)
            .Connection(Scenario.DaysAgo(5), 7, [1])    // current
            .Connection(Scenario.DaysAgo(25), 7, [2])   // due soon
            .Connection(Scenario.DaysAgo(40), 7, [3])   // overdue
            .Need(1, person: 4);
        var list = Build(scenario);

        Assert.Equal(["need:1", "rule:1:person:3", "rule:1:person:2", "rule:1:person:1", "rule:1:person:4"], Keys(list).Take(5).ToArray());
        Assert.Equal([CareRank.Need, CareRank.Overdue, CareRank.DueSoon, CareRank.Current], list.Rows.Take(4).Select(r => r.Rank).ToArray());
    }

    [Fact]
    public void Among_needs_the_longest_waiting_comes_first()
    {
        var scenario = new Scenario().Person(1).Person(2).Need(1, person: 1, raisedOn: Scenario.DaysAgo(2)).Need(2, person: 2, raisedOn: Scenario.DaysAgo(9));
        Assert.Equal(["need:2", "need:1"], Keys(Build(scenario)));
    }

    [Fact]
    public void Among_overdue_rows_greater_lateness_comes_first_across_rules_with_different_intervals()
    {
        var scenario = new Scenario().Person(1).Person(2, status: Scenario.Attender).Rule(1, intervalDays: 30).Rule(2, intervalDays: 365, kinds: [Scenario.Card], statuses: [Scenario.Attender])
            .Connection(Scenario.DaysAgo(44), 7, [1])                       // 14 days late on 30
            .Connection(Scenario.DaysAgo(379), 7, [2], kind: Scenario.Card); // 14 days late on 365
        var list = Build(scenario);
        Assert.Equal("rule:1:person:1", list.Rows[0].Key);
        Assert.True(list.Rows.Single(r => r.Key == "rule:2:person:2").State!.Lateness < list.Rows[0].State!.Lateness);
    }

    [Fact]
    public void Among_current_rows_the_soonest_due_comes_first()
    {
        var scenario = new Scenario().Person(1).Person(2).Rule(1, intervalDays: 100)
            .Connection(Scenario.DaysAgo(5), 7, [1]).Connection(Scenario.DaysAgo(20), 7, [2]);
        Assert.Equal(["rule:1:person:2", "rule:1:person:1"], Keys(Build(scenario)));
    }

    [Fact]
    public void A_person_with_an_open_need_and_an_overdue_rule_has_two_rows_and_two_rules_give_a_row_each()
    {
        var scenario = new Scenario().Person(1).Rule(1).Rule(2, intervalDays: 365).Need(1, person: 1);
        Assert.Equal(3, Build(scenario).Rows.Count);
    }

    [Fact]
    public void A_rule_or_need_of_another_team_gives_this_team_no_row_and_a_team_with_neither_has_no_rows()
    {
        var scenario = new Scenario().Person(1).Team(2, TeamType.Committee, 7).Rule(1, team: 2).Need(1, person: 1, team: 2);
        Assert.Empty(Build(scenario, 1).Rows);
        Assert.Equal(2, Build(scenario, 2).Rows.Count);
    }

    [Fact]
    public void Equal_lateness_gives_the_same_order_on_every_call()
    {
        var scenario = new Scenario().Person(3).Person(1).Person(2).Rule(1);
        scenario.Connection(Scenario.DaysAgo(40), 7, [3]).Connection(Scenario.DaysAgo(40), 7, [1]).Connection(Scenario.DaysAgo(40), 7, [2]);
        var first = Keys(Build(scenario));
        Assert.Equal(["rule:1:person:1", "rule:1:person:2", "rule:1:person:3"], first);
        Assert.Equal(first, Keys(Build(scenario)));
    }

    [Fact]
    public void Counts_match_the_rows_and_the_count_with_no_one_going_leaves_out_current_rows()
    {
        var scenario = new Scenario().Person(1).Person(2).Person(3).Person(4, statusSetOn: Today).Rule(1)
            .Connection(Scenario.DaysAgo(5), 7, [1]).Connection(Scenario.DaysAgo(25), 7, [2]).Connection(Scenario.DaysAgo(40), 7, [3])
            .Need(1, person: 4).Assignment(8, rule: 1, person: 3, madeOn: Scenario.DaysAgo(1));
        var list = Build(scenario);

        Assert.Equal(1, list.NeedCount);
        Assert.Equal(1, list.OverdueCount);
        Assert.Equal(1, list.DueSoonCount);
        Assert.Equal(2, list.CurrentCount); // Persons 1 and 4; Person 4 also has the Need
        Assert.Equal(2, list.NoOneGoingCount); // the Need and the Due soon row; the Overdue row has someone going, the Current row is not counted
    }

    // Who is going: Standing Teams

    private static Scenario StandingTeam() => new Scenario().Team(1, TeamType.Standing, 7, 8);

    private static int? GoingOn(TeamCareList list, string key) => list.Rows.Single(r => r.Key == key).GoingCaregiverId;

    [Fact]
    public void Standing_team_a_household_row_is_the_holder_of_the_households_standing_assignment()
    {
        var scenario = StandingTeam().Person(1, household: 10).Rule(1, Unit.Household).Standing(7, household: 10);
        var row = Build(scenario).Rows.Single();
        Assert.Equal(7, row.GoingCaregiverId);
        Assert.Equal(GoingSource.StandingAssignment, row.GoingSource);
    }

    [Fact]
    public void Standing_team_a_persons_own_standing_assignment_beats_the_households()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 10).Rule(1)
            .Standing(7, household: 10).Standing(8, person: 2);
        var list = Build(scenario);
        Assert.Equal(7, GoingOn(list, "rule:1:person:1"));
        Assert.Equal(8, GoingOn(list, "rule:1:person:2"));
    }

    [Fact]
    public void Standing_team_a_household_with_no_standing_assignment_has_no_one_going_and_is_counted()
    {
        var list = Build(StandingTeam().Person(1).Rule(1).Connection(Scenario.DaysAgo(40), 7, [1]));
        Assert.Null(list.Rows.Single().GoingCaregiverId);
        Assert.Equal(GoingSource.NoOne, list.Rows.Single().GoingSource);
        Assert.Equal(1, list.NoOneGoingCount);
    }

    [Fact]
    public void Standing_team_ignores_a_deleted_standing_assignment_and_one_in_another_team()
    {
        var scenario = StandingTeam().Team(2, TeamType.Standing, 9).Person(1, household: 10).Rule(1, Unit.Household)
            .Standing(7, household: 10, deleted: true).Standing(9, household: 10, team: 2).Standing(8, household: 10);
        Assert.Equal(8, Build(scenario).Rows.Single().GoingCaregiverId);
        var onlyOthers = StandingTeam().Team(2, TeamType.Standing, 9).Person(1, household: 10).Rule(1, Unit.Household)
            .Standing(7, household: 10, deleted: true).Standing(9, household: 10, team: 2);
        Assert.Null(Build(onlyOthers).Rows.Single().GoingCaregiverId);
    }

    [Fact]
    public void Standing_team_one_standing_assignment_names_who_is_going_on_two_rules_rows()
    {
        var scenario = StandingTeam().Person(1, household: 10).Rule(1, Unit.Household).Rule(2, Unit.Household, intervalDays: 365).Standing(7, household: 10);
        Assert.All(Build(scenario).Rows, r => Assert.Equal(7, r.GoingCaregiverId));
    }

    [Fact]
    public void Standing_team_a_need_goes_to_the_holder_of_the_persons_own_assignment_otherwise_the_households()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 10).Need(1, person: 1).Need(2, person: 2)
            .Standing(7, household: 10).Standing(8, person: 2);
        var list = Build(scenario);
        Assert.Equal(7, GoingOn(list, "need:1"));
        Assert.Equal(8, GoingOn(list, "need:2"));
    }

    [Fact]
    public void The_team_type_alone_decides_whether_standing_assignments_or_assignments_apply()
    {
        var standingWithRotate = StandingTeam().Person(1).Rule(1, continuity: Continuity.Rotate).Standing(7, household: 1);
        Assert.Equal(7, Build(standingWithRotate).Rows.Single().GoingCaregiverId);

        var committeeWithSame = new Scenario().Team(1, TeamType.Committee, 7, 8).Person(1).Rule(1, continuity: Continuity.SameCaregiver)
            .Assignment(8, rule: 1, person: 1);
        Assert.Equal(8, Build(committeeWithSame).Rows.Single().GoingCaregiverId);
    }

    [Fact]
    public void Leftover_assignments_in_a_standing_team_and_leftover_standing_assignments_in_a_committee_team_are_ignored()
    {
        var standing = StandingTeam().Person(1).Rule(1).Assignment(8, rule: 1, person: 1);
        Assert.Null(Build(standing).Rows.Single().GoingCaregiverId);

        var committee = new Scenario().Team(1, TeamType.Committee, 7, 8).Person(1).Rule(1).Standing(7, household: 1);
        Assert.Null(Build(committee).Rows.Single().GoingCaregiverId);
    }

    // Who is going: Committee Teams

    private static Scenario CommitteeTeam() => new Scenario().Team(1, TeamType.Committee, 7, 8, 9);

    [Fact]
    public void Committee_team_an_assignment_made_after_the_rows_last_names_who_is_going()
    {
        var scenario = CommitteeTeam().Person(1).Rule(1).Connection(Scenario.DaysAgo(40), 7, [1]).Assignment(8, rule: 1, person: 1, madeOn: Scenario.DaysAgo(2));
        var row = Build(scenario).Rows.Single();
        Assert.Equal(8, row.GoingCaregiverId);
        Assert.Equal(GoingSource.Assignment, row.GoingSource);
    }

    [Fact]
    public void Committee_team_an_assignment_made_before_a_later_counting_connection_no_longer_counts()
    {
        var scenario = CommitteeTeam().Person(1).Rule(1).Assignment(8, rule: 1, person: 1, madeOn: Scenario.DaysAgo(50)).Connection(Scenario.DaysAgo(40), 7, [1]);
        Assert.Null(Build(scenario).Rows.Single().GoingCaregiverId);
    }

    [Fact]
    public void Committee_team_an_assignment_stays_open_however_long_ago_it_was_made()
    {
        var scenario = CommitteeTeam().Person(1).Rule(1).Assignment(8, rule: 1, person: 1, madeOn: Scenario.DaysAgo(365));
        Assert.Equal(8, Build(scenario).Rows.Single().GoingCaregiverId);
    }

    [Fact]
    public void Committee_team_an_attempted_or_declined_connection_after_the_assignment_leaves_it_open()
    {
        var scenario = CommitteeTeam().Person(1).Rule(1).Assignment(8, rule: 1, person: 1, madeOn: Scenario.DaysAgo(10))
            .Connection(Scenario.DaysAgo(5), 8, [1], outcome: Outcome.Attempted).Connection(Scenario.DaysAgo(4), 8, [1], outcome: Outcome.Declined);
        Assert.Equal(8, Build(scenario).Rows.Single().GoingCaregiverId);
    }

    [Fact]
    public void Committee_team_a_deleted_assignment_is_ignored_and_a_household_assignment_names_a_household_row()
    {
        var deleted = CommitteeTeam().Person(1).Rule(1).Assignment(8, rule: 1, person: 1, deleted: true);
        Assert.Null(Build(deleted).Rows.Single().GoingCaregiverId);

        var household = CommitteeTeam().Person(1, household: 10).Person(2, household: 10).Rule(1, Unit.Household).Assignment(9, rule: 1, household: 10);
        Assert.Equal(9, Build(household).Rows.Single().GoingCaregiverId);
    }

    [Fact]
    public void Committee_team_an_assignment_for_a_need_is_open_while_the_need_is_and_closed_when_the_need_closes()
    {
        var open = CommitteeTeam().Person(1).Need(1, person: 1).Assignment(8, need: 1, madeOn: Scenario.DaysAgo(30));
        Assert.Equal(8, Build(open).Rows.Single().GoingCaregiverId);

        var closed = CommitteeTeam().Person(1).Need(1, person: 1).Assignment(8, need: 1).Connection(Scenario.DaysAgo(1), 8, [1], need: 1);
        Assert.Empty(Build(closed).Rows);
    }
}
