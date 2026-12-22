using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

public class StateTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static RuleState StateOf(Scenario scenario, int subject = 1, int ruleId = 1, FineTuningValues? tuning = null, DateOnly? day = null, Unit unit = Unit.Person)
    {
        var snapshot = scenario.Build();
        return RuleStates.GetStates(snapshot, tuning ?? FineTuningValues.Defaults, day ?? Today)
            .Single(s => s.RuleId == ruleId && s.Subject == new CareSubject(unit, subject));
    }

    /// <summary>A Person under a rule with the given Interval whose last visit was <paramref name="daysAgo"/> days ago.</summary>
    private static Scenario VisitedDaysAgo(int daysAgo, int interval = 30) =>
        new Scenario().Person(1).Rule(1, intervalDays: interval).Connection(Scenario.DaysAgo(daysAgo), 7, [1]);

    [Fact]
    public void A_last_visit_well_inside_the_interval_is_current()
    {
        var state = StateOf(VisitedDaysAgo(5));
        Assert.Equal(CareState.Current, state.State);
        Assert.Equal(Scenario.DaysAgo(5).AddDays(30), state.Due);
        Assert.Equal(25, state.DaysUntilDue);
        Assert.Equal(new LastCountedConnection(1, Scenario.DaysAgo(5), 7), state.Last);
    }

    [Fact]
    public void Due_soon_begins_exactly_at_the_start_of_the_window_and_the_day_before_is_current()
    {
        // 30 days: a quarter is 7.5, rounded up to 8 days, so Due soon begins 8 days before Due, 22 days after the visit.
        Assert.Equal(CareState.DueSoon, StateOf(VisitedDaysAgo(22)).State);
        Assert.Equal(CareState.Current, StateOf(VisitedDaysAgo(21)).State);
    }

    [Fact]
    public void Today_equal_to_due_is_due_soon_and_the_day_after_is_overdue()
    {
        Assert.Equal(CareState.DueSoon, StateOf(VisitedDaysAgo(30)).State);
        var overdue = StateOf(VisitedDaysAgo(31));
        Assert.Equal(CareState.Overdue, overdue.State);
        Assert.Equal(-1, overdue.DaysUntilDue);
    }

    [Theory]
    [InlineData(7, 2)]
    [InlineData(30, 8)]
    [InlineData(91, 23)]
    [InlineData(365, 30)]
    public void The_due_soon_window_is_a_quarter_of_the_interval_rounded_up_never_under_2_days_nor_over_30(int interval, int expectedDays)
    {
        Assert.Equal(expectedDays, RuleStates.DueSoonWindowDays(interval, FineTuningValues.Defaults));
    }

    [Fact]
    public void The_due_soon_window_uses_the_fine_tuning_values_it_is_given()
    {
        Assert.Equal(15, RuleStates.DueSoonWindowDays(30, new FineTuningValues { DueSoonSharePercent = 50 }));
        Assert.Equal(5, RuleStates.DueSoonWindowDays(7, new FineTuningValues { DueSoonFewestDays = 5 }));
        Assert.Equal(10, RuleStates.DueSoonWindowDays(365, new FineTuningValues { DueSoonMostDays = 10 }));
    }

    [Fact]
    public void The_same_row_on_the_same_day_is_current_with_the_defaults_and_due_soon_with_a_larger_share()
    {
        var scenario = VisitedDaysAgo(18);
        Assert.Equal(CareState.Current, StateOf(scenario).State);
        Assert.Equal(CareState.DueSoon, StateOf(scenario, tuning: new FineTuningValues { DueSoonSharePercent = 50 }).State);
    }

    [Fact]
    public void Someone_never_visited_is_not_overdue_the_day_they_come_under_the_rule_and_is_due_one_interval_later()
    {
        var today = new Scenario().Person(1, statusSetOn: Today).Rule(1);
        var state = StateOf(today);
        Assert.Equal(CareState.Current, state.State);
        Assert.Equal(Today.AddDays(30), state.Due);
        Assert.Null(state.Last);
        Assert.Equal(Today, state.CoveredSince);
    }

    [Fact]
    public void Someone_never_visited_is_due_soon_on_the_interval_day_and_overdue_the_day_after()
    {
        var due = new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(30)).Rule(1);
        Assert.Equal(CareState.DueSoon, StateOf(due).State);
        Assert.Equal(0, StateOf(due).DaysUntilDue);

        var overdue = new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(31)).Rule(1);
        Assert.Equal(CareState.Overdue, StateOf(overdue).State);
    }

    [Fact]
    public void Someone_covered_for_longer_than_the_interval_is_overdue_measured_from_covered_since_plus_the_interval()
    {
        var state = StateOf(new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(60)).Rule(1));
        Assert.Equal(CareState.Overdue, state.State);
        Assert.Equal(Scenario.DaysAgo(30), state.Due);
        Assert.Equal(1.0, state.Lateness, 6);
    }

    [Fact]
    public void A_connection_dated_before_covered_since_leaves_due_measured_from_covered_since()
    {
        var scenario = new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(10)).Rule(1).Connection(Scenario.DaysAgo(50), 7, [1]);
        var state = StateOf(scenario);
        Assert.Equal(Scenario.DaysAgo(10).AddDays(30), state.Due);
        Assert.Equal(Scenario.DaysAgo(50), state.Last!.Date);
    }

    [Fact]
    public void Lateness_is_zero_on_the_due_date_and_negative_before_it()
    {
        Assert.Equal(0.0, StateOf(VisitedDaysAgo(30)).Lateness);
        Assert.True(StateOf(VisitedDaysAgo(10)).Lateness < 0);
        Assert.Equal(-20.0 / 30, StateOf(VisitedDaysAgo(10)).Lateness, 6);
    }

    [Fact]
    public void Two_weeks_late_on_a_monthly_rule_is_later_than_two_weeks_late_on_a_yearly_rule()
    {
        var monthly = StateOf(VisitedDaysAgo(44, 30));
        var yearly = StateOf(VisitedDaysAgo(379, 365));
        Assert.True(monthly.Lateness > yearly.Lateness);
        Assert.Equal(14.0 / 30, monthly.Lateness, 6);
    }

    [Fact]
    public void Each_rule_is_tracked_independently_and_the_worst_state_is_the_persons_state()
    {
        var scenario = new Scenario().Person(1).Rule(1, intervalDays: 30).Rule(2, intervalDays: 90, kinds: [Scenario.Visit])
            .Rule(3, intervalDays: 365).Connection(Scenario.DaysAgo(45), 7, [1]);
        Assert.Equal(CareState.Overdue, StateOf(scenario, ruleId: 1).State);
        Assert.Equal(CareState.Current, StateOf(scenario, ruleId: 2).State);
        Assert.Equal(CareState.Overdue, RuleStates.WorstStateByPerson(scenario.Build(), FineTuningValues.Defaults, Today)[1]);
    }

    [Fact]
    public void The_worst_state_ranks_overdue_over_due_soon_over_current()
    {
        var scenario = new Scenario().Person(1).Rule(1, intervalDays: 30).Rule(2, intervalDays: 365).Connection(Scenario.DaysAgo(25), 7, [1]);
        Assert.Equal(CareState.DueSoon, RuleStates.WorstStateByPerson(scenario.Build(), FineTuningValues.Defaults, Today)[1]);
    }

    [Fact]
    public void A_person_covered_only_through_a_household_rule_takes_the_households_state_and_an_uncovered_person_has_none()
    {
        var scenario = new Scenario().Person(1, household: 10).Person(2, household: 10, status: Scenario.Attender).Person(3, status: Scenario.Attender)
            .Rule(1, Unit.Household).Connection(Scenario.DaysAgo(50), 7, [1]);
        var worst = RuleStates.WorstStateByPerson(scenario.Build(), FineTuningValues.Defaults, Today);
        Assert.Equal(CareState.Overdue, worst[1]);
        Assert.Equal(CareState.Overdue, worst[2]);
        Assert.False(worst.ContainsKey(3));
    }

    [Fact]
    public void Logging_a_counting_connection_turns_an_overdue_row_current_and_deleting_it_turns_it_back()
    {
        var overdue = VisitedDaysAgo(50);
        Assert.Equal(CareState.Overdue, StateOf(overdue).State);
        Assert.Equal(CareState.Current, StateOf(VisitedDaysAgo(50).Connection(Today, 7, [1])).State);
        Assert.Equal(CareState.Overdue, StateOf(VisitedDaysAgo(50).Connection(Today, 7, [1], deleted: true)).State);
    }

    [Fact]
    public void Changing_the_interval_changes_the_state_with_nothing_else_changed()
    {
        Assert.Equal(CareState.Overdue, StateOf(VisitedDaysAgo(50, 30)).State);
        Assert.Equal(CareState.Current, StateOf(VisitedDaysAgo(50, 90)).State);
    }

    [Fact]
    public void Ending_the_circumstance_removes_the_row_entirely()
    {
        var scenario = new Scenario().Person(1).Circumstance(1, Scenario.HomeBound, end: Today.AddDays(-1)).Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Empty(RuleStates.GetStates(scenario.Build(), FineTuningValues.Defaults, Today));
    }

    [Fact]
    public void Asking_about_an_earlier_date_gives_the_state_as_of_that_date()
    {
        var scenario = VisitedDaysAgo(40);
        Assert.Equal(CareState.Overdue, StateOf(scenario).State);
        Assert.Equal(CareState.Current, StateOf(scenario, day: Scenario.DaysAgo(30)).State);
    }

    [Fact]
    public void The_last_connection_is_the_most_recent_counting_one_ignoring_more_recent_ones_that_do_not_count()
    {
        var scenario = VisitedDaysAgo(20).Connection(Scenario.DaysAgo(2), 8, [1], outcome: Outcome.Attempted).Connection(Scenario.DaysAgo(1), 8, [1], kind: Scenario.Card);
        var state = StateOf(scenario);
        Assert.Equal(Scenario.DaysAgo(20), state.Last!.Date);
        Assert.Equal(7, state.Last.CaregiverId);
    }
}
