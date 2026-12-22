using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

public class InsightsGroupingTests
{
    private static readonly DateOnly Today = Scenario.Today;
    private static readonly CareSubject Person1 = CareSubject.OfPerson(1);

    private static ExperiencedContinuity? Pattern(Scenario scenario, FineTuningValues? tuning = null, DateOnly? asOf = null, CareSubject? subject = null, int rule = 1)
    {
        var snapshot = scenario.Build();
        return InsightsGroupings.ExperiencedContinuityOf(snapshot, tuning ?? FineTuningValues.Defaults, snapshot.Rules.Single(r => r.Id == rule), subject ?? Person1, asOf ?? Today);
    }

    private static Scenario By(params int[] caregivers)
    {
        var scenario = new Scenario().Person(1).Rule(1);
        for (var i = 0; i < caregivers.Length; i++)
        {
            scenario.Connection(Scenario.DaysAgo(100 - (i * 10)), caregivers[i], [1]);
        }

        return scenario;
    }

    [Fact]
    public void One_caregiver_for_all_three_is_same_caregiver()
    {
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(By(7, 7, 7)));
    }

    [Theory]
    [InlineData(7, 7, 8)]
    [InlineData(7, 8, 7)]
    [InlineData(8, 7, 7)]
    public void Two_caregivers_in_any_order_is_a_small_set(int a, int b, int c)
    {
        Assert.Equal(ExperiencedContinuity.SmallSet, Pattern(By(a, b, c)));
    }

    [Fact]
    public void Three_different_caregivers_is_rotating()
    {
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(By(7, 8, 9)));
    }

    [Fact]
    public void Only_the_last_three_are_looked_at()
    {
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(By(8, 7, 7, 7)));
    }

    [Fact]
    public void With_no_counting_connection_there_is_no_pattern()
    {
        Assert.Null(Pattern(By()));
    }

    [Fact]
    public void Fewer_connections_than_the_window_are_judged_as_they_are()
    {
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(By(7)));
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(By(7, 7)));
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(By(7, 8)));
    }

    [Theory]
    [InlineData(19, false)]
    [InlineData(20, true)]
    [InlineData(21, true)]
    public void A_count_meets_the_minimum_at_the_fine_tuning_value(int count, bool expected)
    {
        Assert.Equal(expected, InsightsGroupings.MeetsMinimum(count, FineTuningValues.Defaults));
    }

    [Fact]
    public void The_minimum_follows_the_fine_tuning_value()
    {
        var thirty = new FineTuningValues { InsightsMinimumConnectionsWithMood = 30 };
        Assert.False(InsightsGroupings.MeetsMinimum(29, thirty));
        Assert.True(InsightsGroupings.MeetsMinimum(30, thirty));
    }

    [Fact]
    public void Attempted_declined_deleted_and_unaccepted_connections_are_not_among_the_three()
    {
        var scenario = By(7, 7)
            .Connection(Scenario.DaysAgo(5), 8, [1], outcome: Outcome.Attempted)
            .Connection(Scenario.DaysAgo(4), 8, [1], outcome: Outcome.Declined)
            .Connection(Scenario.DaysAgo(3), 8, [1], deleted: true)
            .Connection(Scenario.DaysAgo(2), 8, [1], kind: Scenario.Card);
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(scenario));
    }

    [Fact]
    public void As_of_an_earlier_date_only_connections_on_or_before_it_are_looked_at()
    {
        var scenario = By(7, 7, 7, 8, 9);
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(scenario));
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(scenario, asOf: Scenario.DaysAgo(100 - 20)));
    }

    [Fact]
    public void A_household_rule_pools_connections_with_different_persons_of_the_household()
    {
        var scenario = new Scenario().Person(1, household: 10).Person(2, household: 10).Rule(1, Unit.Household)
            .Connection(Scenario.DaysAgo(30), 7, [1]).Connection(Scenario.DaysAgo(20), 8, [2]).Connection(Scenario.DaysAgo(10), 9, [1, 2]);
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(scenario, subject: CareSubject.OfHousehold(10)));
    }

    [Fact]
    public void A_person_under_two_rules_accepting_different_kinds_can_have_a_different_pattern_under_each()
    {
        var scenario = new Scenario().Person(1).Rule(1).Rule(2, kinds: [Scenario.Card])
            .Connection(Scenario.DaysAgo(30), 7, [1]).Connection(Scenario.DaysAgo(25), 8, [1], kind: Scenario.Card)
            .Connection(Scenario.DaysAgo(20), 7, [1]).Connection(Scenario.DaysAgo(15), 8, [1], kind: Scenario.Card)
            .Connection(Scenario.DaysAgo(10), 7, [1]).Connection(Scenario.DaysAgo(5), 8, [1], kind: Scenario.Card);
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(scenario, rule: 1));
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(scenario, rule: 2));
        var mixed = scenario.Connection(Scenario.DaysAgo(1), 9, [1]);
        Assert.Equal(ExperiencedContinuity.SmallSet, Pattern(mixed, rule: 1));
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(mixed, rule: 2));
    }

    [Fact]
    public void The_rules_own_continuity_plays_no_part()
    {
        var scenario = new Scenario().Person(1).Rule(1, continuity: Continuity.Rotate)
            .Connection(Scenario.DaysAgo(30), 7, [1]).Connection(Scenario.DaysAgo(20), 7, [1]).Connection(Scenario.DaysAgo(10), 7, [1]);
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(scenario));
    }

    [Fact]
    public void With_a_window_of_two_one_caregiver_is_same_and_two_different_is_rotating_and_with_four_the_groups_move()
    {
        var two = new FineTuningValues { ContinuityWindowConnections = 2 };
        Assert.Equal(ExperiencedContinuity.SameCaregiver, Pattern(By(7, 7), two));
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(By(7, 8), two));

        var four = new FineTuningValues { ContinuityWindowConnections = 4 };
        Assert.Equal(ExperiencedContinuity.SmallSet, Pattern(By(7, 8, 7, 8), four));
        Assert.Equal(ExperiencedContinuity.SmallSet, Pattern(By(7, 8, 9, 7), four));
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(By(6, 7, 8, 9), four));
        Assert.Equal(ExperiencedContinuity.Rotating, Pattern(By(7, 8, 9), four));
        Assert.Equal(ExperiencedContinuity.SmallSet, Pattern(By(7, 8, 8), four));
    }

    // Late bands: a 30-day Rule unless stated.

    private static ConnectionLateness Band(Scenario scenario, int connectionId, FineTuningValues? tuning = null, int rule = 1)
    {
        var snapshot = scenario.Build();
        return InsightsGroupings.LateBands(snapshot, tuning ?? FineTuningValues.Defaults, snapshot.Rules.Single(r => r.Id == rule), Person1, Today).Single(b => b.ConnectionId == connectionId);
    }

    /// <summary>A Person covered since long ago whose previous visit was 30 days before the Connection under test, which is made <paramref name="daysAfterDue"/> days after Due.</summary>
    private static Scenario Second(int daysAfterDue, int interval = 30) =>
        new Scenario().Person(1).Rule(1, intervalDays: interval)
            .Connection(Scenario.DaysAgo(200), 7, [1], id: 1)
            .Connection(Scenario.DaysAgo(200).AddDays(interval + daysAfterDue), 7, [1], id: 2);

    [Theory]
    [InlineData(-5, LateBand.OnTime)]
    [InlineData(0, LateBand.OnTime)]
    [InlineData(1, LateBand.LittleLate)]
    [InlineData(15, LateBand.LittleLate)]
    [InlineData(16, LateBand.VeryLate)]
    public void A_connection_is_on_time_a_little_late_or_very_late_against_the_due_date_before_it(int daysAfterDue, LateBand expected)
    {
        var result = Band(Second(daysAfterDue), 2);
        Assert.Equal(expected, result.Band);
        Assert.Equal(Scenario.DaysAgo(200).AddDays(30), result.DueDate);
        Assert.Equal(Math.Max(0, daysAfterDue), result.DaysLate);
    }

    [Fact]
    public void An_odd_interval_has_its_boundary_at_half_an_interval_exactly()
    {
        // 7 days: half is 3.5, so 3 days late is a little late and 4 is very late.
        Assert.Equal(LateBand.LittleLate, Band(Second(3, 7), 2).Band);
        Assert.Equal(LateBand.VeryLate, Band(Second(4, 7), 2).Band);
    }

    [Fact]
    public void The_due_date_ignores_attempted_declined_and_deleted_connections_in_between()
    {
        var scenario = Second(1)
            .Connection(Scenario.DaysAgo(200).AddDays(10), 8, [1], outcome: Outcome.Attempted)
            .Connection(Scenario.DaysAgo(200).AddDays(20), 8, [1], deleted: true);
        Assert.Equal(Scenario.DaysAgo(200).AddDays(30), Band(scenario, 2).DueDate);
    }

    [Fact]
    public void A_first_connection_is_measured_from_covered_since_plus_the_interval()
    {
        var first = new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(100)).Rule(1, tookEffectOn: Scenario.DaysAgo(100))
            .Connection(Scenario.DaysAgo(100).AddDays(20), 7, [1], id: 1);
        Assert.Equal(LateBand.OnTime, Band(first, 1).Band);

        var late = new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(100)).Rule(1, tookEffectOn: Scenario.DaysAgo(100))
            .Connection(Scenario.DaysAgo(100).AddDays(40), 7, [1], id: 1);
        Assert.Equal(LateBand.LittleLate, Band(late, 1).Band);
        Assert.Equal(10, Band(late, 1).DaysLate);
    }

    [Fact]
    public void A_connection_dated_before_covered_since_with_none_before_it_is_on_time()
    {
        var scenario = new Scenario().Person(1, statusSetOn: Scenario.DaysAgo(10)).Rule(1).Connection(Scenario.DaysAgo(50), 7, [1], id: 1);
        Assert.Equal(LateBand.OnTime, Band(scenario, 1).Band);
    }

    [Fact]
    public void Two_weeks_late_is_a_little_late_on_a_monthly_rule_and_very_late_on_a_weekly_rule()
    {
        Assert.Equal(LateBand.LittleLate, Band(Second(14, 30), 2).Band);
        Assert.Equal(LateBand.VeryLate, Band(Second(14, 7), 2).Band);
    }

    [Fact]
    public void One_connection_counting_toward_two_rules_has_a_band_under_each()
    {
        var scenario = new Scenario().Person(1).Rule(1, intervalDays: 30).Rule(2, intervalDays: 7)
            .Connection(Scenario.DaysAgo(200), 7, [1], id: 1).Connection(Scenario.DaysAgo(200).AddDays(44), 7, [1], id: 2);
        Assert.Equal(LateBand.LittleLate, Band(scenario, 2, rule: 1).Band);
        Assert.Equal(LateBand.VeryLate, Band(scenario, 2, rule: 2).Band);
    }

    [Fact]
    public void The_late_share_in_fine_tuning_is_used()
    {
        var quarter = new FineTuningValues { InsightsLittleLatePercent = 20 };
        Assert.Equal(LateBand.VeryLate, Band(Second(10), 2, quarter).Band);
        var whole = new FineTuningValues { InsightsLittleLatePercent = 100 };
        Assert.Equal(LateBand.LittleLate, Band(Second(30), 2, whole).Band);
    }

    [Fact]
    public void The_band_agrees_with_the_state_on_the_day_it_was_made()
    {
        // Made on a day the row was Overdue: never on time. Made on a day it was Current or Due soon: always on time.
        foreach (var daysAfterDue in new[] { -20, -8, -1, 0, 1, 5, 40 })
        {
            var scenario = Second(daysAfterDue);
            var snapshot = scenario.Build();
            var madeOn = snapshot.Connections.Single(c => c.Id == 2).Date;
            var stateThen = RuleStates.GetStates(snapshot with { Connections = snapshot.Connections.Where(c => c.Id == 1).ToList() }, FineTuningValues.Defaults, madeOn).Single();
            Assert.Equal(stateThen.State != Abstractions.CareList.CareState.Overdue, Band(scenario, 2).Band == LateBand.OnTime);
        }
    }
}
