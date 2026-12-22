using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Insights;

/// <summary>The sentence under each chart: composed in Domain so it is covered here, and never a difference when a side has not enough yet.</summary>
public class RuleInsightsSentenceTests : InsightsTest
{
    private static DateOnly TookEffect => Today.AddDays(-306);

    private async Task<(ChurchConnections.Tests.Data.TestChurch Church, int Rule, int Team, int[] Caregivers, int Ann)> SetUpAsync()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        await SetFineTuningAsync(church, new FineTuningValues { InsightsMinimumConnectionsWithMood = 5 });
        var rule = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: TookEffect);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        return (church, rule, team, caregivers, ann);
    }

    /// <summary>Ann: five Visits by one Caregiver. Bob: seven, rotating through three. Carl: seven, two Caregivers in pairs.</summary>
    private static async Task AddThreeShapesAsync(ChurchConnections.Tests.Data.TestChurch church, int team, int[] giver, int ann, int bobLift, int carlLift)
    {
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        var carl = await church.AddPersonAsync("Carl", "Visitee");
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(giver[0], 296 - (30 * i), 3, 4)));
        await AddVisitsAsync(church, team, [bob], Enumerable.Range(0, 7).Select(i => new Visit(giver[i % 3], 296 - (30 * i), 2, 2 + bobLift)));
        int[] pairs = [0, 0, 1, 1, 0, 0, 1];
        await AddVisitsAsync(church, team, [carl], pairs.Select((c, i) => new Visit(giver[c], 296 - (30 * i), 3, 3 + carlLift)));
    }

    [Fact]
    public async Task With_no_group_having_enough_the_sentences_say_so_and_the_page_reads_as_honest_when_a_church_has_just_started()
    {
        var (church, rule, _, _, _) = await SetUpAsync();

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("None of these has enough Connections yet to show Lift.", insights.ContinuityLiftFinding);
        Assert.Equal("None of these has enough Connections yet to show Lift.", insights.IntervalLiftFinding);
        Assert.Equal("None of these has enough Connections yet to show an Arrival trend.", insights.ContinuityTrendFinding);
        Assert.Equal("None of these has enough Connections yet to show an Arrival trend.", insights.IntervalTrendFinding);
    }

    [Fact]
    public async Task With_one_group_having_enough_the_Lift_sentence_says_there_is_nothing_to_compare_and_never_names_a_group_without_enough()
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(giver[0], 296 - (30 * i), 3, 4)));
        await AddVisitsAsync(church, team, [bob], [new Visit(giver[0], 296), new Visit(giver[1], 266), new Visit(giver[2], 236)]);

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("Only Same Caregiver has enough Connections to show Lift (+1.0 faces); nothing to compare it with yet.", insights.ContinuityLiftFinding);
        Assert.DoesNotContain("Rotating", insights.ContinuityLiftFinding);
    }

    [Fact]
    public async Task Lift_is_about_the_same_when_the_highest_and_lowest_are_within_a_fifth_of_a_face()
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        await AddThreeShapesAsync(church, team, giver, ann, bobLift: 1, carlLift: 1);
        // Same Caregiver +1.0, Rotating +1.0 and Small set +1.0.

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("Lift is about the same for Same Caregiver, Small set and Rotating, near +1.0 faces.", insights.ContinuityLiftFinding);
    }

    [Fact]
    public async Task Lift_names_the_highest_and_the_lowest_of_three_groups()
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        await AddThreeShapesAsync(church, team, giver, ann, bobLift: 2, carlLift: 0);
        // Same Caregiver (5 of +1, 1 of +2, 2 of 0) is +0.9, Rotating +2.0, Small set +0.0.

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("Lift is highest for Rotating (+2.0 faces) and lowest for Small set (+0.0).", insights.ContinuityLiftFinding);
    }

    [Fact]
    public async Task Lift_says_higher_and_lower_when_two_groups_have_enough_and_a_minus_sign_for_a_negative()
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(giver[0], 296 - (30 * i), 3, 4)));
        await AddVisitsAsync(church, team, [bob], Enumerable.Range(0, 6).Select(i => new Visit(giver[i % 3], 296 - (30 * i), 4, 3)));

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("Lift is higher for Same Caregiver (+0.7 faces) than for Rotating (-1.0).", insights.ContinuityLiftFinding);
    }

    [Theory]
    [InlineData(1, 5, "rose", "Low to Content")]
    [InlineData(5, 1, "fell", "Content to Low")]
    [InlineData(3, 3, "held about level", "around Neutral")]
    public async Task Arrival_trend_says_for_the_group_whether_Arrival_rose_fell_or_held_using_the_Anchor_words(int from, int to, string verb, string span)
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        // Five visits, a month apart, from 121 days ago to yesterday, with Arrival moving evenly from one face to the other.
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(giver[0], 121 - (30 * i), from + ((to - from) * i / 4), 3)));
        await using (var context = church.Context())
        {
            var anchors = await context.MoodAnchors.ToListAsync();
            anchors.Single(a => a.Face == 2).Phrase = "Low";
            anchors.Single(a => a.Face == 4).Phrase = "Content";
            await context.SaveChangesAsync();
        }

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal($"Over 12 months, Arrival {verb} for Same Caregiver ({span}). Not shown, not enough yet: Small set (0 Connections) and Rotating (0 Connections).", insights.ContinuityTrendFinding);
    }

    [Fact]
    public async Task Arrival_trend_uses_the_churchs_current_Anchor_wording_and_names_a_group_without_enough_after_the_sentence()
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        var bob = await church.AddPersonAsync("Bob", "Visitee");
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(giver[0], 121 - (30 * i), 1 + i, 3)));
        await AddVisitsAsync(church, team, [bob], [new Visit(giver[0], 296), new Visit(giver[1], 266), new Visit(giver[2], 236)]);
        await using (var context = church.Context())
        {
            var anchors = await context.MoodAnchors.ToListAsync();
            anchors.Single(a => a.Face == 2).Phrase = "Struggling";
            anchors.Single(a => a.Face == 4).Phrase = "Bright";
            await context.SaveChangesAsync();
        }

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("Over 12 months, Arrival rose for Same Caregiver (Struggling to Bright). Not shown, not enough yet: Small set (0 Connections) and Rotating (2 Connections).", insights.ContinuityTrendFinding);
    }

    [Fact]
    public async Task The_Interval_sentences_read_the_same_way_over_the_Interval_groups()
    {
        var (church, rule, team, giver, ann) = await SetUpAsync();
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 5).Select(i => new Visit(giver[0], 296 - (30 * i), 3, 4)));

        var insights = (await InsightsAsAdminAsync(church, rule))!;

        Assert.Equal("Only On time has enough Connections to show Lift (+1.0 faces); nothing to compare it with yet.", insights.IntervalLiftFinding);
        Assert.StartsWith("Over 12 months, Arrival held about level for On time", insights.IntervalTrendFinding);
    }
}
