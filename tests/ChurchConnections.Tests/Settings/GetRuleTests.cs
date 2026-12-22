using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Settings;

/// <summary>What the editor starts from and offers, through <see cref="IGetRuleService"/> and <see cref="IGetRuleChoicesService"/>.</summary>
public class GetRuleTests : RulesTest
{
    [Fact]
    public async Task A_saved_Rule_comes_back_as_a_draft_of_its_parts()
    {
        var church = await NewChurchAsync();

        var draft = await DraftOfAsync(church, "Monthly home bound visit");

        Assert.Equal(await church.RuleIdAsync("Monthly home bound visit"), draft.Id);
        Assert.Equal("Monthly home bound visit", draft.Name);
        Assert.Equal(await church.TeamIdAsync("We Care Committee"), draft.TeamId);
        Assert.Equal(Unit.Person, draft.Unit);
        Assert.Equal(Continuity.SmallSet, draft.Continuity);
        Assert.Equal(30, draft.IntervalDays);
        Assert.Equal((await IdsAsync(church, "status", "Member", "Regular attender")).Order(), draft.MembershipStatusIds.Order());
        Assert.Equal(await IdsAsync(church, "circumstance", "Home bound"), draft.CircumstanceTypeIds);
        Assert.Equal(await IdsAsync(church, "kind", "Visit"), draft.KindIds);
        Assert.Equal(await IdsAsync(church, "reason", "We Care"), draft.ReasonIds);
    }

    [Fact]
    public async Task A_Rule_that_is_not_there_is_null_and_so_is_another_churchs()
    {
        var church = await NewChurchAsync("First church");
        var other = await NewChurchAsync("Second church");

        Assert.Null(await AdminService<IGetRuleService>(church).GetAsync(999_999));
        Assert.Null(await AdminService<IGetRuleService>(church).GetAsync(await other.RuleIdAsync("Yearly Elder visit")));
    }

    [Fact]
    public async Task A_new_Rule_starts_as_a_complete_sentence()
    {
        var church = await NewChurchAsync();
        var service = AdminService<IGetRuleService>(church);

        var draft = await service.GetNewAsync();

        Assert.Null(draft.Id);
        Assert.Equal("", draft.Name);
        Assert.Equal(Unit.Person, draft.Unit);
        Assert.Equal(await church.TeamIdAsync("Elders"), draft.TeamId);
        Assert.Equal((await IdsAsync(church, "status", "Member", "Regular attender")).Order(), draft.MembershipStatusIds.Order());
        Assert.Empty(draft.CircumstanceTypeIds);
        Assert.Equal(await IdsAsync(church, "kind", "Visit"), draft.KindIds);
        Assert.Equal(await IdsAsync(church, "reason", "Elder visit"), draft.ReasonIds);
        Assert.Equal(Continuity.Any, draft.Continuity);
        Assert.Equal(30, draft.IntervalDays);
        var preview = await AdminService<IPreviewRuleService>(church).PreviewAsync(draft);
        Assert.Equal("Every member or regular attender Person should receive a visit from anyone in Elders every month.", preview.Sentence.Text);
    }

    [Fact]
    public async Task A_new_Rule_still_starts_with_the_starter_statuses_after_a_church_renames_them()
    {
        var church = await NewChurchAsync();
        await using (var context = church.Context())
        {
            (await context.MembershipStatuses.SingleAsync(s => s.Name == "Member")).Name = "Full member";
            (await context.MembershipStatuses.SingleAsync(s => s.Name == "Regular attender")).Name = "Attender";
            await context.SaveChangesAsync();
        }

        var draft = await AdminService<IGetRuleService>(church).GetNewAsync();

        Assert.Equal((await IdsAsync(church, "status", "Full member", "Attender")).Order(), draft.MembershipStatusIds.Order());
    }

    [Fact]
    public async Task The_editor_is_offered_every_list_with_Sensitive_marks_and_the_four_Continuities_and_seven_Intervals()
    {
        var church = await NewChurchAsync();

        var choices = await AdminService<IGetRuleChoicesService>(church).GetAsync();

        Assert.Equal(["Member", "Regular attender", "Child", "Inactive", "Moved away", "Deceased"], choices.MembershipStatuses.Select(c => c.Name));
        Assert.Equal(["Visit", "Call", "Card", "Message"], choices.Kinds.Select(c => c.Name));
        Assert.Equal(["Elders", "We Care Committee", "Pastor"], choices.Teams.Select(c => c.Name));
        Assert.True(choices.Reasons.Single(r => r.Name == "Bereavement").IsSensitive);
        Assert.False(choices.Reasons.Single(r => r.Name == "Hospital").IsSensitive);
        Assert.True(choices.CircumstanceTypes.Single(c => c.Name == "Grieving").IsSensitive);
        Assert.Equal(
            [Continuity.SameCaregiver, Continuity.SmallSet, Continuity.Rotate, Continuity.Any],
            choices.Continuities.Select(c => c.Value));
        Assert.Equal("a small set of Caregivers", choices.Continuities[1].Wording);
        Assert.Equal([7, 14, 30, 61, 91, 182, 365], choices.Intervals.Select(i => i.Days));
        Assert.Equal("every month", choices.Intervals.Single(i => i.Days == 30).Wording);
    }

    [Fact]
    public async Task A_Kind_retired_from_the_list_is_not_offered()
    {
        var church = await NewChurchAsync();
        await using (var context = church.Context())
        {
            context.Kinds.Single(k => k.Name == "Card").IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var choices = await AdminService<IGetRuleChoicesService>(church).GetAsync();

        Assert.DoesNotContain(choices.Kinds, k => k.Name == "Card");
    }
}
