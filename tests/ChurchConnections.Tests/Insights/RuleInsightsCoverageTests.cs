using ChurchConnections.Abstractions.Insights;

namespace ChurchConnections.Tests.Insights;

/// <summary>Coverage is drawn only from the counts saved each month: a month nobody counted is a gap, and no past month is rebuilt.</summary>
public class RuleInsightsCoverageTests : InsightsTest
{
    private static DateOnly Month(int month) => new(2026, month, 1);

    [Fact]
    public async Task With_no_count_saved_every_month_is_absent_and_the_sentences_say_Coverage_fills_in_month_by_month()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        // Connections in past months produce no figure for those months.
        await AddSteadySeriesAsync(church, team, ann, caregivers[0], 5);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(12, insights.Coverage.Count);
        Assert.All(insights.Coverage, c => Assert.Null(c.PercentCurrent));
        Assert.All(insights.Coverage, c => Assert.Null(c.UncoveredCount));
        Assert.Equal("Coverage is counted once a month, and this chart will fill in month by month from here.", insights.CoveragePercentFinding);
        Assert.Equal("Uncovered Persons are counted once a month across the whole church, and this chart will fill in month by month from here.", insights.CoverageUncoveredFinding);
    }

    [Fact]
    public async Task Months_with_a_saved_count_carry_their_percent_and_Uncovered_count_and_the_others_are_gaps()
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await SaveCoverageAsync(church, ruleId, Month(9), covered: 40, current: 20);
        await SaveCoverageAsync(church, ruleId, Month(11), covered: 30, current: 27);
        await SaveUncoveredAsync(church, Month(9), 6);
        await SaveUncoveredAsync(church, Month(12), 2);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;
        var byMonth = insights.Coverage.ToDictionary(c => c.Start.Month);

        Assert.Equal(50, byMonth[9].PercentCurrent);
        Assert.Equal(6, byMonth[9].UncoveredCount);
        Assert.Null(byMonth[10].PercentCurrent);
        Assert.Null(byMonth[10].UncoveredCount);
        Assert.Equal(90, byMonth[11].PercentCurrent);
        Assert.Null(byMonth[11].UncoveredCount);
        Assert.Null(byMonth[12].PercentCurrent);
        Assert.Equal(2, byMonth[12].UncoveredCount);
        Assert.Equal(3, insights.Coverage.Count(c => c.PercentCurrent is not null || c.UncoveredCount is not null));
    }

    [Fact]
    public async Task A_month_in_which_the_Rule_covered_nobody_has_no_percent()
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await SaveCoverageAsync(church, ruleId, Month(11), covered: 0, current: 0);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Null(insights.Coverage.Single(c => c.Start.Month == 11).PercentCurrent);
        Assert.Equal("This Rule covered no one in the months counted so far.", insights.CoveragePercentFinding);
    }

    [Theory]
    [InlineData(40, 20, 60, 36, "60% of covered Persons were Current in December, up from 50% in September.")]
    [InlineData(40, 20, 30, 9, "30% of covered Persons were Current in December, down from 50% in September.")]
    [InlineData(40, 20, 40, 19, "48% of covered Persons were Current in December, about the same as in September (50%).")]
    public async Task The_percent_sentence_compares_the_latest_month_with_the_first_month_that_has_a_count(int firstCovered, int firstCurrent, int lastCovered, int lastCurrent, string expected)
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await SaveCoverageAsync(church, ruleId, Month(9), firstCovered, firstCurrent);
        await SaveCoverageAsync(church, ruleId, Month(12), lastCovered, lastCurrent);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(expected, insights.CoveragePercentFinding);
    }

    [Fact]
    public async Task With_one_saved_month_the_sentence_gives_its_figure_and_no_comparison()
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await SaveCoverageAsync(church, ruleId, Month(12), 50, 34);
        await SaveUncoveredAsync(church, Month(12), 1);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal("68% of covered Persons were Current in December.", insights.CoveragePercentFinding);
        Assert.Equal("1 Person in the whole church was Uncovered in December.", insights.CoverageUncoveredFinding);
    }

    [Theory]
    [InlineData(6, 2, "2 Persons in the whole church were Uncovered in December, down from 6 in September.")]
    [InlineData(2, 6, "6 Persons in the whole church were Uncovered in December, up from 2 in September.")]
    [InlineData(4, 4, "4 Persons in the whole church were Uncovered in December, the same as in September.")]
    public async Task The_Uncovered_sentence_compares_the_latest_month_with_the_first(int first, int last, string expected)
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        await SaveUncoveredAsync(church, Month(9), first);
        await SaveUncoveredAsync(church, Month(12), last);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.Equal(expected, insights.CoverageUncoveredFinding);
    }

    [Fact]
    public async Task Another_Rules_counts_and_another_churchs_counts_are_not_read()
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        var otherRuleId = await AddRuleAsync(church, "Another test visit", team);
        await SaveCoverageAsync(church, otherRuleId, Month(12), 10, 10);
        var (other, _, _) = await ChurchWithCaregiversAsync();
        await SaveUncoveredAsync(other, Month(12), 9);

        var insights = (await InsightsAsAdminAsync(church, ruleId))!;

        Assert.All(insights.Coverage, c => Assert.Null(c.PercentCurrent));
        Assert.All(insights.Coverage, c => Assert.Null(c.UncoveredCount));
    }
}
