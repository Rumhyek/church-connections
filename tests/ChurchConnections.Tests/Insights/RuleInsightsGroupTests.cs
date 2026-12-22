using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Insights;

/// <summary>How Connections are grouped, counted and measured: Continuity, Interval, the minimum, Lift and Arrival trend.</summary>
public class RuleInsightsGroupTests : InsightsTest
{
    private static readonly FineTuningValues MinimumFive = new() { InsightsMinimumConnectionsWithMood = 5 };

    /// <summary>A Rule that took effect long enough ago for a series that starts 296 days ago to begin on time.</summary>
    private static DateOnly TookEffect => Today.AddDays(-306);

    /// <summary>Visits a month apart by one Caregiver, oldest at 296 days ago, so every one is on time.</summary>
    private static IEnumerable<Visit> OnTimeFromTheStart(int caregiver, int count, int arrival = 3, int departure = 4) =>
        Enumerable.Range(0, count).Select(i => new Visit(caregiver, 296 - (30 * i), arrival, departure));

    private static InsightGroup Group(RuleInsights insights, InsightsPattern pattern) =>
        insights.Continuity.Concat(insights.Interval).Single(g => g.Pattern == pattern);

    [Fact]
    public async Task A_group_with_19_Connections_with_Mood_has_a_count_and_nothing_to_draw_and_with_20_has_Lift_and_a_trend()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        await AddVisitsAsync(church, team, [ann], OnTimeFromTheStart(caregivers[0], 10));
        await AddVisitsAsync(church, team, [bob], OnTimeFromTheStart(caregivers[0], 9));

        var nineteen = (await InsightsAsAdminAsync(church, ruleId))!;
        await AddVisitsAsync(church, team, [bob], [new Visit(caregivers[0], 296 - (30 * 9))]);
        var twenty = (await InsightsAsAdminAsync(church, ruleId))!;

        var short19 = Group(nineteen, InsightsPattern.SameCaregiver);
        Assert.Equal(19, short19.ConnectionCount);
        Assert.False(short19.HasEnough);
        Assert.Null(short19.Lift);
        Assert.Null(short19.ArrivalByMonth);

        var full20 = Group(twenty, InsightsPattern.SameCaregiver);
        Assert.Equal(20, full20.ConnectionCount);
        Assert.True(full20.HasEnough);
        Assert.Equal(1.0, full20.Lift);
        Assert.NotNull(full20.ArrivalByMonth);
    }

    [Fact]
    public async Task The_edge_moves_with_the_churchs_minimum()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        await AddVisitsAsync(church, team, [ann], OnTimeFromTheStart(caregivers[0], 10));

        var byDefault = Group((await InsightsAsAdminAsync(church, ruleId))!, InsightsPattern.SameCaregiver);
        await SetFineTuningAsync(church, new FineTuningValues { InsightsMinimumConnectionsWithMood = 10 });
        var atTen = (await InsightsAsAdminAsync(church, ruleId))!;
        await SetFineTuningAsync(church, new FineTuningValues { InsightsMinimumConnectionsWithMood = 11 });
        var atEleven = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.False(byDefault.HasEnough);
        Assert.True(Group(atTen, InsightsPattern.SameCaregiver).HasEnough);
        Assert.Equal(10, atTen.MinimumCount);
        Assert.False(Group(atEleven, InsightsPattern.SameCaregiver).HasEnough);
    }

    [Fact]
    public async Task Only_completed_Connections_with_both_faces_of_an_accepted_Kind_and_Reason_for_a_covered_Visitee_inside_the_Timeline_are_counted()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var weCare = await church.ReasonIdAsync("We Care");
        await using (var context = church.Context())
        {
            var rule = await context.Rules.Include(r => r.AcceptedReasons).SingleAsync(r => r.Id == ruleId);
            rule.AcceptedReasons.Add(new RuleAcceptedReason { ReasonId = weCare });
            await context.SaveChangesAsync();
        }

        var ann = await church.AddPersonAsync("Ann", "Visitee");
        var uncovered = await church.AddPersonAsync("Una", "Visitee", status: "Inactive");
        await AddVisitsAsync(church, team, [ann], OnTimeFromTheStart(caregivers[0], 6));
        // Every one of these is left out of every count.
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[0], 5, Arrival: null, Departure: null), new Visit(caregivers[0], 6, Arrival: 3, Departure: null), new Visit(caregivers[0], 7, Arrival: null, Departure: 4)]);
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[1], 8)], outcome: Outcome.Attempted);
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[1], 9)], outcome: Outcome.Declined);
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[1], 10)], kind: "Card");
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[1], 11)], reason: "Hospital");
        await AddVisitsAsync(church, team, [uncovered], [new Visit(caregivers[1], 12)]);
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[1], 400)]);
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[1], 13)]);
        await using (var context = church.Context())
        {
            var last = await context.Connections.OrderByDescending(c => c.Id).FirstAsync();
            last.IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(6, insights.Continuity.Sum(g => g.ConnectionCount));
        Assert.Equal(6, insights.Interval.Sum(g => g.ConnectionCount));
    }

    [Fact]
    public async Task Lift_is_the_mean_of_Departure_minus_Arrival_and_may_be_negative()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        await AddVisitsAsync(church, team, [ann], OnTimeFromTheStart(caregivers[0], 5, arrival: 4, departure: 1));
        await AddVisitsAsync(church, team, [bob], OnTimeFromTheStart(caregivers[0], 5, arrival: 4, departure: 3));

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;
        await SetFineTuningAsync(church, MinimumFive);
        var five = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Null(Group(insights, InsightsPattern.SameCaregiver).Lift);
        Assert.Equal(-2.0, Group(five, InsightsPattern.SameCaregiver).Lift);
        Assert.Equal(-2.0, Group(five, InsightsPattern.OnTime).Lift);
        Assert.Equal(-2.0, five.LiftScale.Low);
        Assert.Equal(1.5, five.LiftScale.High);
    }

    [Fact]
    public async Task Both_Lift_charts_share_one_scale_that_spans_the_Continuity_and_the_Interval_groups()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        await SetFineTuningAsync(church, MinimumFive);
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        await AddVisitsAsync(church, team, [ann], OnTimeFromTheStart(caregivers[0], 5, arrival: 3, departure: 3));
        // Bob's first visit is on time and the next five are 29 days late, which is very late: Lift +3 for them.
        await AddVisitsAsync(church, team, [bob], Enumerable.Range(0, 6).Select(i => new Visit(caregivers[0], 296 - (59 * i), Arrival: 1, Departure: 4)));

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(3.0, Group(insights, InsightsPattern.VeryLate).Lift);
        Assert.True(Group(insights, InsightsPattern.SameCaregiver).Lift < 3.0);
        Assert.Equal(0.0, insights.LiftScale.Low);
        Assert.Equal(3.0, insights.LiftScale.High);
    }

    [Theory]
    [InlineData(Continuity.SameCaregiver, InsightsPattern.SameCaregiver)]
    [InlineData(Continuity.SmallSet, InsightsPattern.SmallSet)]
    [InlineData(Continuity.Rotate, InsightsPattern.Rotating)]
    [InlineData(Continuity.Any, null)]
    public async Task The_pattern_the_Rule_asks_for_is_marked_and_a_Rule_for_anyone_marks_none(Continuity asked, InsightsPattern? expected)
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, continuity: asked);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(expected, insights.AskedPattern);
    }

    [Fact]
    public async Task The_groups_are_the_patterns_and_Intervals_that_happened_whatever_the_Rule_asks_for()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Rotating asked", team, continuity: Continuity.Rotate, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        await AddVisitsAsync(church, team, [ann], OnTimeFromTheStart(caregivers[2], 3));

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal([InsightsPattern.SameCaregiver, InsightsPattern.SmallSet, InsightsPattern.Rotating], insights.Continuity.Select(g => g.Pattern));
        Assert.Equal([InsightsPattern.OnTime, InsightsPattern.LittleLate, InsightsPattern.VeryLate], insights.Interval.Select(g => g.Pattern));
        Assert.Equal(3, Group(insights, InsightsPattern.SameCaregiver).ConnectionCount);
        Assert.Equal(0, Group(insights, InsightsPattern.Rotating).ConnectionCount);
    }

    [Fact]
    public async Task Each_Connection_is_grouped_by_the_pattern_of_the_last_three_that_end_with_it()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        // By c0, c0, c1, c2, c3: the pattern was same Caregiver, same, small set, then rotating twice more.
        int[] by = [caregivers[0], caregivers[0], caregivers[1], caregivers[2], caregivers[3]];
        await AddVisitsAsync(church, team, [ann], by.Select((c, i) => new Visit(c, 296 - (30 * i))));

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(2, Group(insights, InsightsPattern.SameCaregiver).ConnectionCount);
        Assert.Equal(1, Group(insights, InsightsPattern.SmallSet).ConnectionCount);
        Assert.Equal(2, Group(insights, InsightsPattern.Rotating).ConnectionCount);
    }

    [Fact]
    public async Task A_changed_late_band_moves_Connections_between_the_Interval_groups_with_nothing_recalculated()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        // The first is on time; the next four are made 20 days after they were due.
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(caregivers[0], 296 - (50 * i))));

        var byDefault = (await InsightsAsAdminAsync(church, ruleId))!;
        await SetFineTuningAsync(church, new FineTuningValues { InsightsLittleLatePercent = 100 });
        var wider = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal([1, 0, 4], byDefault.Interval.Select(g => g.ConnectionCount));
        Assert.Equal([1, 4, 0], wider.Interval.Select(g => g.ConnectionCount));
        Assert.Equal(50, byDefault.LateBandPercent);
        Assert.Equal(100, wider.LateBandPercent);
    }

    [Fact]
    public async Task Arrival_by_month_is_the_mean_Arrival_face_with_a_gap_for_a_month_without_Connections()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        await SetFineTuningAsync(church, MinimumFive);
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: Today.AddDays(-131));
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        // Arrival 1, 2, 3 and 4 in August to November; December has 5 and 3. January to July have none.
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(1, 5).Select(face => new Visit(caregivers[0], 1 + (30 * (face - 1)), Arrival: 6 - face, Departure: 6 - face)));
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[0], 2, Arrival: 3, Departure: 3)]);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;
        var trend = Group(insights, InsightsPattern.SameCaregiver).ArrivalByMonth!;

        Assert.Equal(12, trend.Count);
        Assert.Equal(new double?[] { null, null, null, null, null, null, null, 1.0, 2.0, 3.0, 4.0, 4.0 }, trend);
    }
}
