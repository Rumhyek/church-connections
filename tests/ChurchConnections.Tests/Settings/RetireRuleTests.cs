using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>Retiring a Rule and bringing it back, through <see cref="IRetireRuleService"/> and <see cref="IRestoreRuleService"/>.</summary>
public class RetireRuleTests : RulesTest
{
    [Fact]
    public async Task A_retired_Rule_moves_to_the_retired_list_and_its_Persons_become_Uncovered_when_no_other_Rule_covers_them()
    {
        var small = await SmallChurchAsync();
        var id = await small.Church.RuleIdAsync("Monthly home bound visit");

        var retired = await AdminService<IRetireRuleService>(small.Church).RetireAsync(id);

        Assert.True(retired);
        var overview = await AdminService<IGetRulesService>(small.Church).GetAsync();
        Assert.DoesNotContain(overview.Teams.SelectMany(t => t.Rules), r => r.Id == id);
        var item = Assert.Single(overview.Retired);
        Assert.Equal("Monthly home bound visit", item.Name);
        Assert.Equal("Every member or regular attender Person who is home bound should receive a visit from a small set of Caregivers in We Care Committee every month.", item.Sentence.Text);
        Assert.Contains("Cora Cobbury", overview.UncoveredNames);
        Assert.DoesNotContain("Eli Elmstead", overview.UncoveredNames);
        Assert.Equal(3, overview.RuleCount);
    }

    [Fact]
    public async Task Connections_logged_under_a_retired_Rule_are_still_there()
    {
        var small = await SmallChurchAsync();
        var caregiver = await small.Church.AddPersonAsync("Mabel", "Mossgrove");
        var team = await small.Church.TeamIdAsync("We Care Committee");
        var connection = await small.Church.AddConnectionAsync(caregiver, team, new DateOnly(2026, 12, 1), small.Cora);

        await AdminService<IRetireRuleService>(small.Church).RetireAsync(await small.Church.RuleIdAsync("Monthly home bound visit"));

        await using var context = small.Church.Context();
        Assert.True(await context.Connections.AnyAsync(c => c.Id == connection && !c.IsDeleted));
    }

    [Fact]
    public async Task Retiring_changes_the_Care_lists_at_once()
    {
        var small = await SmallChurchAsync();
        var id = await small.Church.RuleIdAsync("Monthly home bound visit");
        await AdminService<IRetireRuleService>(small.Church).RetireAsync(id);

        var loaded = await AsAdmin(small.Church).GetRequiredService<ChurchConnections.Domain.RulesModule.ILoadCareSnapshotProcessor>().LoadAsync();

        Assert.DoesNotContain(loaded.Snapshot.Rules, r => r.Id == id);
    }

    [Fact]
    public async Task Bringing_a_Rule_back_returns_it_with_every_part_as_it_was()
    {
        var small = await SmallChurchAsync();
        var before = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var id = before.Id!.Value;
        await AdminService<IRetireRuleService>(small.Church).RetireAsync(id);
        Assert.Null(await AdminService<IGetRuleService>(small.Church).GetAsync(id));

        var restored = await AdminService<IRestoreRuleService>(small.Church).RestoreAsync(id);

        Assert.True(restored);
        var after = await AdminService<IGetRuleService>(small.Church).GetAsync(id);
        Assert.Equal(before.Name, after!.Name);
        Assert.Equal(before.TeamId, after.TeamId);
        Assert.Equal(before.Unit, after.Unit);
        Assert.Equal(before.Continuity, after.Continuity);
        Assert.Equal(before.IntervalDays, after.IntervalDays);
        Assert.Equal(before.MembershipStatusIds, after.MembershipStatusIds);
        Assert.Equal(before.CircumstanceTypeIds, after.CircumstanceTypeIds);
        Assert.Equal(before.KindIds, after.KindIds);
        Assert.Equal(before.ReasonIds, after.ReasonIds);
        var overview = await AdminService<IGetRulesService>(small.Church).GetAsync();
        Assert.Empty(overview.Retired);
        Assert.DoesNotContain("Cora Cobbury", overview.UncoveredNames);
    }

    [Fact]
    public async Task Retiring_or_restoring_a_Rule_that_is_not_there_changes_nothing()
    {
        var church = await NewChurchAsync("First church");
        var other = await NewChurchAsync("Second church");
        var othersRule = await other.RuleIdAsync("Yearly Elder visit");

        Assert.False(await AdminService<IRetireRuleService>(church).RetireAsync(999_999));
        Assert.False(await AdminService<IRetireRuleService>(church).RetireAsync(othersRule));
        Assert.False(await AdminService<IRestoreRuleService>(church).RestoreAsync(await church.RuleIdAsync("Yearly Elder visit")));
        Assert.Equal(4, (await AdminService<IGetRulesService>(other).GetAsync()).RuleCount);
    }

    [Fact]
    public async Task Retiring_and_restoring_are_audited()
    {
        var church = await NewChurchAsync();
        var id = await church.RuleIdAsync("Weekly hospital visit");

        await AdminService<IRetireRuleService>(church).RetireAsync(id);
        await AdminService<IRestoreRuleService>(church).RestoreAsync(id);

        await using var context = church.Context();
        var actions = await context.AuditEntries.Where(e => e.RecordType == "Rule" && e.RecordId == id).OrderBy(e => e.Id).Select(e => e.Action).ToListAsync();
        Assert.Equal([AuditAction.Removed, AuditAction.Changed], actions.TakeLast(2));
    }
}
