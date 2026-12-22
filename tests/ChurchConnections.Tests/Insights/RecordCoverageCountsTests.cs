using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Insights;

/// <summary>The monthly job's Service: one row per Rule in use and one church-wide Uncovered count, safe to repeat, never an earlier month.</summary>
public class RecordCoverageCountsTests : InsightsTest
{
    private static readonly DateOnly December = new(2026, 12, 1);

    private IRecordCoverageCountsService Recorder(TestChurch church) => OpenInsights(church, null).GetRequiredService<IRecordCoverageCountsService>();

    /// <summary>
    /// A monthly Rule for Members and three of them: Ann seen 10 days ago (Current), Cy seen 25 days ago (Due soon) and Bea
    /// never seen (Overdue). Bram and Dov are active and no Rule covers them. The Caregivers are Inactive and covered by nothing.
    /// </summary>
    private async Task<(TestChurch Church, int Team, int Rule)> SceneAsync()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var rule = await AddRuleAsync(church, "Monthly test visit", team);
        var ann = await church.AddPersonAsync("Ann", "Visitee");
        var cy = await church.AddPersonAsync("Cy", "Visitee");
        await church.AddPersonAsync("Bea", "Visitee");
        await church.AddPersonAsync("Bram", "Bramford", status: "Regular attender");
        await church.AddPersonAsync("Dov", "Dunstead", status: "Child");
        await church.AddConnectionAsync(caregivers[0], team, Today.AddDays(-10), ann);
        await church.AddConnectionAsync(caregivers[0], team, Today.AddDays(-25), cy);
        return (church, team, rule);
    }

    private static async Task<List<RuleCoverageCount>> RowsAsync(TestChurch church)
    {
        await using var context = church.Context();
        return await context.RuleCoverageCounts.AsNoTracking().OrderBy(c => c.RuleId).ThenBy(c => c.Month).ToListAsync();
    }

    private static async Task<List<UncoveredCount>> UncoveredRowsAsync(TestChurch church)
    {
        await using var context = church.Context();
        return await context.UncoveredCounts.AsNoTracking().OrderBy(c => c.Month).ToListAsync();
    }

    [Fact]
    public async Task One_run_writes_a_row_for_each_Rule_in_use_and_one_Uncovered_count_for_this_month()
    {
        var (church, _, rule) = await SceneAsync();
        var wrote = await Recorder(church).RecordAsync(church.Id);

        Assert.True(wrote);
        var rows = await RowsAsync(church);
        var mine = rows.Single(r => r.RuleId == rule);
        Assert.Equal(December, mine.Month);
        Assert.Equal(3, mine.CoveredCount);
        Assert.Equal(1, mine.CurrentCount);
        Assert.Equal(await RuleCountAsync(church), rows.Count);
        Assert.All(rows, r => Assert.Equal(December, r.Month));
        var uncovered = Assert.Single(await UncoveredRowsAsync(church));
        Assert.Equal(December, uncovered.Month);
        Assert.Equal(2, uncovered.Count);
    }

    private static async Task<int> RuleCountAsync(TestChurch church)
    {
        await using var context = church.Context();
        return await context.Rules.CountAsync();
    }

    [Fact]
    public async Task A_second_run_in_the_same_month_writes_nothing_and_changes_nothing()
    {
        var (church, _, rule) = await SceneAsync();
        await Recorder(church).RecordAsync(church.Id);
        var before = await RowsAsync(church);

        // The world changes in between; the saved counts do not.
        await church.AddPersonAsync("Eve", "Visitee");
        var wrote = await Recorder(church).RecordAsync(church.Id);

        Assert.False(wrote);
        Assert.Equal(before.Select(r => (r.RuleId, r.Month, r.CoveredCount, r.CurrentCount)), (await RowsAsync(church)).Select(r => (r.RuleId, r.Month, r.CoveredCount, r.CurrentCount)));
        Assert.Single(await UncoveredRowsAsync(church));
        Assert.Equal(3, (await RowsAsync(church)).Single(r => r.RuleId == rule).CoveredCount);
    }

    [Fact]
    public async Task A_run_never_writes_an_earlier_month_so_a_month_the_job_missed_stays_a_gap()
    {
        var (church, _, rule) = await SceneAsync();
        await Recorder(church).RecordAsync(church.Id);

        Clock.Advance(TimeSpan.FromDays(62));   // 2027-02-20: January was never counted.
        await Recorder(church).RecordAsync(church.Id);

        var months = (await RowsAsync(church)).Where(r => r.RuleId == rule).Select(r => r.Month).ToList();
        Assert.Equal([December, new DateOnly(2027, 2, 1)], months);
        Assert.Equal([December, new DateOnly(2027, 2, 1)], (await UncoveredRowsAsync(church)).Select(r => r.Month));
    }

    [Fact]
    public async Task A_retired_Rule_gets_no_row_while_retired_and_keeps_the_rows_it_had()
    {
        var (church, _, rule) = await SceneAsync();
        await Recorder(church).RecordAsync(church.Id);
        await using (var context = church.Context())
        {
            (await context.Rules.SingleAsync(r => r.Id == rule)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        Clock.Advance(TimeSpan.FromDays(35));
        await Recorder(church).RecordAsync(church.Id);

        await using var read = church.Context();
        var rows = await read.RuleCoverageCounts.AsNoTracking().Where(r => r.RuleId == rule).ToListAsync();
        Assert.Equal([December], rows.Select(r => r.Month));
    }

    [Fact]
    public async Task A_Household_Rules_counts_are_in_Households()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var rule = await AddRuleAsync(church, "Household test visit", team, Unit.Household);
        var fenwick = await church.AddHouseholdAsync("Fenwick");
        var fay = await church.AddPersonAsync("Fay", "Fenwick", fenwick);
        await church.AddPersonAsync("Gus", "Fenwick", fenwick);
        var other = await church.AddPersonAsync("Ona", "Otherhouse");
        await church.AddConnectionAsync(caregivers[0], team, Today.AddDays(-5), fay);
        Assert.True(other > 0);

        await Recorder(church).RecordAsync(church.Id);

        var mine = (await RowsAsync(church)).Single(r => r.RuleId == rule);
        Assert.Equal(2, mine.CoveredCount);
        Assert.Equal(1, mine.CurrentCount);
    }

    [Fact]
    public async Task Two_churches_counts_are_kept_apart_and_running_for_one_leaves_the_other_alone()
    {
        var (church, _, rule) = await SceneAsync();
        var (other, otherTeam, _) = await ChurchWithCaregiversAsync();
        var otherRule = await AddRuleAsync(other, "Elsewhere visit", otherTeam);
        await other.AddPersonAsync("Zed", "Elsewhere");

        await Recorder(church).RecordAsync(church.Id);

        Assert.Empty(await RowsAsync(other));
        Assert.Empty(await UncoveredRowsAsync(other));

        var written = await Recorder(church).RecordForEveryChurchAsync();

        Assert.Equal(1, written);
        Assert.Equal(1, (await RowsAsync(other)).Single(r => r.RuleId == otherRule).CoveredCount);
        Assert.DoesNotContain(await RowsAsync(church), r => r.RuleId == otherRule);
        Assert.Equal(3, (await RowsAsync(church)).Single(r => r.RuleId == rule).CoveredCount);
    }

    [Fact]
    public async Task The_counts_follow_the_churchs_Due_soon_value_at_the_time()
    {
        var (church, _, rule) = await SceneAsync();
        // Cy is due in 5 days. By default she is Due soon (a quarter of 30 days is 8); with the window cut to 2 days she is Current.
        await SetFineTuningAsync(church, new FineTuningValues { DueSoonSharePercent = 5 });

        await Recorder(church).RecordAsync(church.Id);

        Assert.Equal(2, (await RowsAsync(church)).Single(r => r.RuleId == rule).CurrentCount);
    }

    [Fact]
    public async Task Saved_counts_are_never_read_to_decide_whether_someone_is_due_even_when_made_deliberately_wrong()
    {
        var (church, team, rule) = await SceneAsync();
        var login = church.AdminLoginId;
        var before = await Call(church, login).GetRequiredService<IGetCareListService>().GetAsync(team);

        await Recorder(church).RecordAsync(church.Id);
        await using (var context = church.Context())
        {
            var mine = await context.RuleCoverageCounts.SingleAsync(c => c.RuleId == rule);
            mine.CoveredCount = 999;
            mine.CurrentCount = 999;
            await context.SaveChangesAsync();
        }

        var after = await Call(church, login).GetRequiredService<IGetCareListService>().GetAsync(team);

        Assert.Equal(before.OverdueCount, after.OverdueCount);
        Assert.Equal(before.DueSoonCount, after.DueSoonCount);
        Assert.Equal(before.Rows.Select(r => (r.Key, r.State, r.Due)), after.Rows.Select(r => (r.Key, r.State, r.Due)));
    }

    [Fact]
    public async Task One_church_failing_does_not_stop_the_others()
    {
        var (church, _, _) = await SceneAsync();
        var (other, _, _) = await ChurchWithCaregiversAsync();
        // The other church already holds a Rule row for December but no Uncovered row, so writing its month collides with the
        // unique index. That failure must not stop the church that has nothing in the way.
        await using (var context = other.Context())
        {
            context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = await context.Rules.Select(r => r.Id).FirstAsync(), Month = December, CoveredCount = 1, CurrentCount = 0 });
            await context.SaveChangesAsync();
        }

        var written = await Recorder(church).RecordForEveryChurchAsync();

        Assert.Equal(1, written);
        Assert.NotEmpty(await RowsAsync(church));
    }
}
