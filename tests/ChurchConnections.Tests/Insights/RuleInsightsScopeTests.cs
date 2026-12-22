using System.Collections;
using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Insights;

/// <summary>The span of the charts follows the church's Timeline length, and nothing in the result can name a Caregiver or a Person (ADR 0005).</summary>
public class RuleInsightsScopeTests : InsightsTest
{
    [Theory]
    [InlineData(6, "2026-07-01")]
    [InlineData(12, "2026-01-01")]
    [InlineData(18, "2025-07-01")]
    [InlineData(24, "2025-01-01")]
    public async Task The_months_follow_the_Timeline_length_and_end_with_the_current_month(int length, string first)
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await using (var context = church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == church.Id)).TimelineMonths = length;
            await context.SaveChangesAsync();
        }

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(length, insights.Months.Count);
        Assert.Equal(DateOnly.Parse(first), insights.Months[0].Start);
        Assert.Equal(new DateOnly(2026, 12, 1), insights.Months[^1].Start);
        Assert.Equal("Dec", insights.Months[^1].Label);
        Assert.Equal(length, insights.Coverage.Count);
    }

    [Fact]
    public async Task A_shorter_Timeline_leaves_out_Connections_before_it_and_a_longer_one_takes_them_in()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: Today.AddDays(-400));
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        // One a month ago and one 200 days ago, which is before July.
        await AddVisitsAsync(church, team, [ann], [new Visit(caregivers[0], 200), new Visit(caregivers[0], 30)]);

        int Counted(RuleInsights i) => i.Continuity.Sum(g => g.ConnectionCount);
        var twelve = (await InsightsAsAdminAsync(church, ruleId))!;
        await using (var context = church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == church.Id)).TimelineMonths = 6;
            await context.SaveChangesAsync();
        }

        var six = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(2, Counted(twelve));
        Assert.Equal(1, Counted(six));
    }

    [Fact]
    public async Task The_card_reads_the_churchs_own_values_and_Anchor_words()
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await SetFineTuningAsync(church, new FineTuningValues { InsightsMinimumConnectionsWithMood = 35, InsightsLittleLatePercent = 80 });

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(35, insights.MinimumCount);
        Assert.Equal(80, insights.LateBandPercent);
        Assert.Equal(3, insights.ContinuityWindow);
        Assert.Equal(["Distressed", "Low", "Neutral", "Content", "Joyful"], insights.AnchorPhrases);
    }

    [Fact]
    public async Task No_property_of_the_result_identifies_a_Caregiver_or_a_Person()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        await SetFineTuningAsync(church, new FineTuningValues { InsightsMinimumConnectionsWithMood = 5 });
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team, tookEffectOn: Today.AddDays(-306));
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        await AddVisitsAsync(church, team, [ann], Enumerable.Range(0, 7).Select(i => new Visit(caregivers[i % 3], 296 - (30 * i))));

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        var strings = new List<string>();
        var types = new HashSet<Type>();
        Walk(insights, strings, types);
        foreach (var text in strings)
        {
            Assert.DoesNotContain("Giver", text);
            Assert.DoesNotContain("Carewell", text);
            Assert.DoesNotContain("Visitee", text);
            Assert.DoesNotContain("Ann", text.Split(' ', ',', '.', '(', ')'));
        }

        foreach (var name in types.SelectMany(t => t.GetProperties()).Select(p => p.Name))
        {
            Assert.DoesNotContain("PersonId", name);
            Assert.DoesNotContain("CaregiverId", name);
            Assert.DoesNotContain("Initials", name);
            Assert.DoesNotContain("VisiteeId", name);
        }
    }

    private static void Walk(object? value, List<string> strings, HashSet<Type> types)
    {
        switch (value)
        {
            case null:
                return;
            case string text:
                strings.Add(text);
                return;
            case IEnumerable items:
                foreach (var item in items)
                {
                    Walk(item, strings, types);
                }

                return;
        }

        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum || type == typeof(DateOnly))
        {
            return;
        }

        types.Add(type);
        foreach (var property in type.GetProperties().Where(p => p.GetIndexParameters().Length == 0))
        {
            Walk(property.GetValue(value), strings, types);
        }
    }
}
