using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>Saving a new or changed Rule, through <see cref="ISaveRuleService"/>, and what a second Service then returns.</summary>
public class SaveRuleTests : RulesTest
{
    [Fact]
    public async Task A_valid_new_Rule_is_listed_under_its_Team_with_its_sentence_and_count()
    {
        var small = await SmallChurchAsync();
        var fresh = await AdminService<IGetRuleService>(small.Church).GetNewAsync();
        var draft = fresh with
        {
            Name = "Attender Households",
            TeamId = await small.Church.TeamIdAsync("Pastor"),
            Unit = Unit.Household,
            MembershipStatusIds = await IdsAsync(small.Church, "status", "Regular attender"),
            IntervalDays = 182,
        };

        var result = await AdminService<ISaveRuleService>(small.Church).SaveAsync(draft);

        Assert.NotNull(result.RuleId);
        Assert.Empty(result.Problems);
        var overview = await AdminService<IGetRulesService>(small.Church).GetAsync();
        var pastor = overview.Teams.Single(t => t.TeamName == "Pastor");
        var saved = pastor.Rules.Single(r => r.Id == result.RuleId);
        Assert.Equal("Attender Households", saved.Name);
        Assert.Equal("Every regular attender Household should receive a visit from anyone in Pastor every six months.", saved.Sentence.Text);
        Assert.Equal(3, saved.CoverCount);
        Assert.Equal(5, overview.RuleCount);
    }

    [Fact]
    public async Task A_Person_a_new_Rule_covers_who_has_never_been_visited_is_not_Overdue_on_the_day_it_is_saved()
    {
        var small = await SmallChurchAsync();
        var draft = (await AdminService<IGetRuleService>(small.Church).GetNewAsync()) with { Name = "Everyone monthly", IntervalDays = 30 };

        var result = await AdminService<ISaveRuleService>(small.Church).SaveAsync(draft);

        var loaded = await AsAdmin(small.Church).GetRequiredService<ILoadCareSnapshotProcessor>().LoadAsync();
        var today = new DateOnly(2026, 12, 20);
        var bram = RuleStates.GetStates(loaded.Snapshot, loaded.FineTuning, today)
            .Single(s => s.RuleId == result.RuleId && s.Subject == CareSubject.OfPerson(small.Bram));
        Assert.Equal(CareState.Current, bram.State);
        Assert.Equal(today.AddDays(30), bram.Due);
    }

    [Fact]
    public async Task Saving_a_Rule_under_a_Team_leaves_that_Teams_type_as_the_Admin_set_it()
    {
        var church = await NewChurchAsync();
        var fresh = await AdminService<IGetRuleService>(church).GetNewAsync();
        var committee = await church.TeamIdAsync("We Care Committee");

        await AdminService<ISaveRuleService>(church).SaveAsync(fresh with { Name = "Anyone from the Committee", TeamId = committee, Continuity = Continuity.SameCaregiver });

        await using var context = church.Context();
        Assert.Equal(TeamType.Committee, (await context.Teams.SingleAsync(t => t.Id == committee)).Type);
    }

    [Fact]
    public async Task A_changed_Rule_replaces_its_parts_and_keeps_the_day_it_took_effect()
    {
        var church = await NewChurchAsync();
        var id = await church.RuleIdAsync("Monthly home bound visit");
        DateOnly tookEffect;
        await using (var context = church.Context())
        {
            tookEffect = (await context.Rules.SingleAsync(r => r.Id == id)).TookEffectOn;
        }

        Clock.Advance(TimeSpan.FromDays(40));
        var draft = (await DraftOfAsync(church, "Monthly home bound visit")) with
        {
            Name = "Home bound, by call",
            KindIds = await IdsAsync(church, "kind", "Call", "Card"),
            ReasonIds = [],
            MembershipStatusIds = await IdsAsync(church, "status", "Member"),
            CircumstanceTypeIds = await IdsAsync(church, "circumstance", "Home bound", "In hospital"),
            IntervalDays = 14,
        };
        var result = await AdminService<ISaveRuleService>(church).SaveAsync(draft);

        Assert.Equal(id, result.RuleId);
        var after = (await AdminService<IGetRuleService>(church).GetAsync(id))!;
        Assert.Equal("Home bound, by call", after.Name);
        Assert.Equal((await IdsAsync(church, "kind", "Call", "Card")).Order(), after.KindIds.Order());
        Assert.Empty(after.ReasonIds);
        Assert.Equal(await IdsAsync(church, "status", "Member"), after.MembershipStatusIds);
        Assert.Equal((await IdsAsync(church, "circumstance", "Home bound", "In hospital")).Order(), after.CircumstanceTypeIds.Order());
        Assert.Equal(14, after.IntervalDays);
        await using var check = church.Context();
        Assert.Equal(tookEffect, (await check.Rules.SingleAsync(r => r.Id == id)).TookEffectOn);
    }

    [Fact]
    public async Task An_invalid_draft_is_refused_with_its_problems_and_nothing_changes()
    {
        var church = await NewChurchAsync();
        var draft = (await DraftOfAsync(church, "Weekly hospital visit")) with { Name = " ", KindIds = [] };

        var result = await AdminService<ISaveRuleService>(church).SaveAsync(draft);

        Assert.Null(result.RuleId);
        Assert.Equal(["Give the Rule a short name.", "Choose at least one Kind."], result.Problems);
        var unchanged = await DraftOfAsync(church, "Weekly hospital visit");
        Assert.Equal(await IdsAsync(church, "kind", "Visit"), unchanged.KindIds);
        var fresh = await AdminService<IGetRuleService>(church).GetNewAsync();
        var refusedNew = await AdminService<ISaveRuleService>(church).SaveAsync(fresh);
        Assert.Null(refusedNew.RuleId);
        Assert.Equal(4, (await AdminService<IGetRulesService>(church).GetAsync()).RuleCount);
    }

    [Fact]
    public async Task A_choice_from_another_church_is_refused()
    {
        var church = await NewChurchAsync("First church");
        var other = await NewChurchAsync("Second church");
        var fresh = (await AdminService<IGetRuleService>(church).GetNewAsync()) with { Name = "Borrowed", KindIds = [await other.KindIdAsync("Call")] };

        var result = await AdminService<ISaveRuleService>(church).SaveAsync(fresh);

        Assert.Null(result.RuleId);
        Assert.NotEmpty(result.Problems);
    }

    [Fact]
    public async Task A_Rule_that_covers_nobody_or_leaves_someone_Uncovered_can_still_be_saved()
    {
        var small = await SmallChurchAsync();
        var homeBound = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var narrowed = homeBound with { MembershipStatusIds = await IdsAsync(small.Church, "status", "Moved away") };

        var result = await AdminService<ISaveRuleService>(small.Church).SaveAsync(narrowed);

        Assert.Equal(homeBound.Id, result.RuleId);
        Assert.Contains("Cora Cobbury", (await AdminService<IGetRulesService>(small.Church).GetAsync()).UncoveredNames);
    }

    [Fact]
    public async Task Saving_a_new_and_a_changed_Rule_is_audited_with_who_made_the_change()
    {
        var church = await NewChurchAsync();
        var fresh = (await AdminService<IGetRuleService>(church).GetNewAsync()) with { Name = "Audited" };
        var added = await AdminService<ISaveRuleService>(church).SaveAsync(fresh);
        await AdminService<ISaveRuleService>(church).SaveAsync((await AdminService<IGetRuleService>(church).GetAsync(added.RuleId!.Value))! with { IntervalDays = 7 });

        await using var context = church.Context();
        var entries = await context.AuditEntries.Where(e => e.RecordType == "Rule" && e.RecordId == added.RuleId).OrderBy(e => e.Id).ToListAsync();

        Assert.Equal(AuditAction.Added, entries[0].Action);
        Assert.Contains(AuditAction.Changed, entries.Select(e => e.Action));
        Assert.All(entries, e => Assert.Equal(church.AdminLoginId, e.LoginId));
    }
}
