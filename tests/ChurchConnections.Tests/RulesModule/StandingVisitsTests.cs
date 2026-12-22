using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

/// <summary>The rules module's answer for a Standing Team: each Caregiver's ranked list, the rows nobody holds, and pace.</summary>
public class StandingVisitsTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static Scenario StandingTeam() => new Scenario().Team(1, TeamType.Standing, 7, 8, 9);

    private static StandingTeamVisits Build(Scenario scenario) =>
        StandingVisits.Build(scenario.Build(), FineTuningValues.Defaults, Today, 1);

    private static string[] Keys(CaregiverVisits list) => list.Rows.Select(r => r.Key).ToArray();

    [Fact]
    public void Every_Caregiver_of_the_Team_has_a_list_in_Team_order_even_when_it_is_empty()
    {
        var scenario = StandingTeam().Person(1, household: 10).Rule(1, Unit.Household).Standing(8, household: 10);
        var visits = Build(scenario);

        Assert.Equal([7, 8, 9], visits.Caregivers.Select(c => c.CaregiverId).ToArray());
        Assert.Empty(visits.Caregivers[0].Rows);
        Assert.Equal(["rule:1:household:10"], Keys(visits.Caregivers[1]));
        Assert.Empty(visits.Caregivers[2].Rows);
        Assert.Null(visits.NoCaregiver);
    }

    [Fact]
    public void Rows_nobody_holds_are_gathered_apart_including_a_Need_for_a_Person_in_a_Household_nobody_holds()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 11).Rule(1, Unit.Household)
            .Standing(7, household: 10).Need(1, person: 2);
        var visits = Build(scenario);

        Assert.Equal(["need:1", "rule:1:household:11"], Keys(visits.NoCaregiver!));
        Assert.Equal(["rule:1:household:10"], Keys(visits.Caregivers[0]));
    }

    [Fact]
    public void A_Household_held_by_someone_no_longer_on_the_Team_is_a_row_nobody_holds_yet()
    {
        // Caregiver 6 was removed from the Team: their Standing assignment is kept but holds nothing.
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 11).Rule(1, Unit.Household)
            .Standing(6, household: 10).Standing(7, household: 11).Need(1, person: 1);
        var visits = Build(scenario);

        Assert.Equal(["need:1", "rule:1:household:10"], Keys(visits.NoCaregiver!));
        Assert.Equal(["rule:1:household:11"], Keys(visits.Caregivers[0]));
        var list = TeamCare.Build(scenario.Build(), FineTuningValues.Defaults, Today, 1);
        Assert.Equal(["rule:1:household:10"], TeamCare.HouseholdsWithNoCaregiver(scenario.Build(), list.Rows).Select(r => r.Key).ToArray());
    }

    [Fact]
    public void A_list_is_ranked_Need_then_Overdue_by_Lateness_then_Due_soon_then_Current_by_soonest_due()
    {
        var scenario = StandingTeam()
            .Person(1, household: 10).Person(2, household: 11).Person(3, household: 12).Person(4, household: 13).Person(5, household: 14).Person(6, household: 15)
            .Rule(1, Unit.Household, intervalDays: 100)
            .Standing(7, household: 10).Standing(7, household: 11).Standing(7, household: 12).Standing(7, household: 13).Standing(7, household: 14).Standing(7, household: 15)
            .Connection(Scenario.DaysAgo(150), 7, [1])   // 50 days late
            .Connection(Scenario.DaysAgo(120), 7, [2])   // 20 days late
            .Connection(Scenario.DaysAgo(90), 7, [3])    // due soon, due in 10
            .Connection(Scenario.DaysAgo(80), 7, [4])    // due soon, due in 20
            .Connection(Scenario.DaysAgo(10), 7, [5])    // current, due in 90
            .Connection(Scenario.DaysAgo(30), 7, [6])    // current, due in 70
            .Need(1, person: 5);
        var list = Build(scenario).Caregivers[0];

        Assert.Equal(
            ["need:1", "rule:1:household:10", "rule:1:household:11", "rule:1:household:12", "rule:1:household:13", "rule:1:household:15", "rule:1:household:14"],
            Keys(list));
    }

    [Fact]
    public void A_short_Interval_a_little_late_outranks_a_long_Interval_the_same_number_of_days_late()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 11, status: Scenario.Attender)
            .Rule(1, Unit.Household, intervalDays: 30)
            .Rule(2, Unit.Household, intervalDays: 365, kinds: [Scenario.Card], statuses: [Scenario.Attender])
            .Standing(7, household: 10).Standing(7, household: 11)
            .Connection(Scenario.DaysAgo(379), 7, [2], kind: Scenario.Card)   // 14 days late on 365
            .Connection(Scenario.DaysAgo(44), 7, [1]);                        // 14 days late on 30
        var list = Build(scenario).Caregivers[0];

        Assert.Equal(["rule:1:household:10", "rule:2:household:11"], Keys(list).Take(2).ToArray());
    }

    [Fact]
    public void Counts_match_the_rows_of_each_list()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 11).Person(3, household: 12).Person(4, household: 13)
            .Rule(1, Unit.Household, intervalDays: 100)
            .Standing(7, household: 10).Standing(7, household: 11).Standing(7, household: 12).Standing(7, household: 13)
            .Connection(Scenario.DaysAgo(150), 7, [1]).Connection(Scenario.DaysAgo(90), 7, [2]).Connection(Scenario.DaysAgo(10), 7, [3]).Connection(Scenario.DaysAgo(10), 7, [4])
            .Need(1, person: 4);
        var list = Build(scenario).Caregivers[0];

        Assert.Equal((1, 1, 1, 2), (list.NeedCount, list.OverdueCount, list.DueSoonCount, list.CurrentCount));
        Assert.Equal(5, list.Rows.Count);
    }

    [Fact]
    public void A_Person_with_a_different_Caregiver_as_an_exception_is_on_that_Caregivers_list_and_not_the_Households()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 10).Rule(1)
            .Standing(7, household: 10).Standing(8, person: 2);
        var visits = Build(scenario);

        Assert.Equal(["rule:1:person:1"], Keys(visits.Caregivers[0]));
        Assert.Equal(["rule:1:person:2"], Keys(visits.Caregivers[1]));
    }

    [Fact]
    public void The_Team_type_alone_decides_so_Rules_that_are_not_same_Caregiver_still_give_lists_by_Standing_assignment()
    {
        var scenario = StandingTeam().Person(1, household: 10).Rule(1, Unit.Household, continuity: Continuity.Rotate).Standing(9, household: 10);
        Assert.Equal(["rule:1:household:10"], Keys(Build(scenario).Caregivers[2]));
    }

    [Fact]
    public void A_Household_newly_covered_and_never_visited_is_not_Overdue_on_the_day_the_Rule_begins_covering_it()
    {
        var scenario = StandingTeam().Person(1, household: 10, statusSetOn: Today).Rule(1, Unit.Household).Standing(7, household: 10);
        var row = Build(scenario).Caregivers[0].Rows.Single();

        Assert.Equal(CareRank.Current, row.Rank);
        Assert.Equal(Today.AddDays(30), row.State!.Due);
    }

    [Fact]
    public void Pace_for_fifty_Households_under_a_yearly_Rule_is_about_one_a_week()
    {
        var scenario = StandingTeam().Rule(1, Unit.Household, intervalDays: 365);
        for (var i = 1; i <= 50; i++)
        {
            scenario.Person(i, household: 100 + i).Standing(7, household: 100 + i);
        }

        var pace = Build(scenario).Caregivers[0].Pace!;

        Assert.Equal(50, pace.Held);
        Assert.Equal(50, pace.HouseholdCount);
        Assert.Equal(0, pace.PersonCount);
        Assert.Equal(50, pace.ConnectionsPerYear, 3);
        Assert.Equal(7, pace.DaysBetween);
    }

    [Fact]
    public void Pace_adds_up_every_Rule_a_Household_is_under_and_counts_the_Household_once()
    {
        var scenario = StandingTeam().Person(1, household: 10).Rule(1, Unit.Household, intervalDays: 365).Rule(2, Unit.Household, intervalDays: 73)
            .Standing(7, household: 10);
        var pace = Build(scenario).Caregivers[0].Pace!;

        Assert.Equal(1, pace.Held);
        Assert.Equal(6, pace.ConnectionsPerYear, 3);
        Assert.Equal(61, pace.DaysBetween);
    }

    [Fact]
    public void A_list_of_only_Needs_or_nothing_has_no_pace()
    {
        var scenario = StandingTeam().Person(1, household: 10).Standing(7, household: 10).Need(1, person: 1);
        var visits = Build(scenario);

        Assert.Null(visits.Caregivers[0].Pace);
        Assert.Null(visits.Caregivers[1].Pace);
    }

    [Fact]
    public void A_deleted_Standing_assignment_and_one_of_another_Team_hold_nothing()
    {
        var scenario = StandingTeam().Team(2, TeamType.Standing, 9).Person(1, household: 10).Rule(1, Unit.Household)
            .Standing(7, household: 10, deleted: true).Standing(9, household: 10, team: 2);
        var visits = Build(scenario);

        Assert.All(visits.Caregivers, c => Assert.Empty(c.Rows));
        Assert.Equal(["rule:1:household:10"], Keys(visits.NoCaregiver!));
    }

    [Fact]
    public void The_Caregiver_holding_a_Person_is_their_own_Standing_assignment_otherwise_the_Households()
    {
        var scenario = StandingTeam().Person(1, household: 10).Person(2, household: 10).Person(3, household: 11)
            .Standing(7, household: 10).Standing(8, person: 2);

        Assert.Equal(7, StandingVisits.CaregiverOfPerson(scenario.Build(), 1, 1));
        Assert.Equal(8, StandingVisits.CaregiverOfPerson(scenario.Build(), 1, 2));
        Assert.Null(StandingVisits.CaregiverOfPerson(scenario.Build(), 1, 3));
    }
}
