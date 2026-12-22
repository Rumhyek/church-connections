using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.LogConnection;

/// <summary>What the Log form starts with, through <see cref="IGetLogConnectionFormService"/>, for a given signed-in user.</summary>
public class GetLogConnectionFormServiceTests : LogConnectionTest
{
    private const string ElderRule = "Yearly Elder visit";
    private const string HomeBoundRule = "Monthly home bound visit";

    private Task<LogConnectionForm> FormAsync(LogScene scene, int loginId, LogStart start) =>
        As(scene.Church, loginId).GetRequiredService<IGetLogConnectionFormService>().GetAsync(start);

    private static async Task StandingAsync(LogScene scene, int teamId, int caregiverId, int householdId)
    {
        await using var context = scene.Church.Context();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = teamId, CaregiverId = caregiverId, HouseholdId = householdId, BeganOn = Today });
        await context.SaveChangesAsync();
    }

    private static async Task AssignAsync(LogScene scene, int caregiverId, int? ruleId = null, int? personId = null, int? needId = null)
    {
        await using var context = scene.Church.Context();
        context.Assignments.Add(new Assignment { CaregiverId = caregiverId, RuleId = ruleId, PersonId = personId, NeedId = needId, MadeOn = Today.AddDays(-1), MadeByLoginId = scene.AdminLogin });
        await context.SaveChangesAsync();
    }

    private static async Task<int> HomeBoundAsync(LogScene scene, int personId)
    {
        await AddCircumstanceAsync(scene.Church, personId, "Home bound", new DateOnly(2025, 6, 1));
        return await scene.Church.RuleIdAsync(HomeBoundRule);
    }

    [Fact]
    public async Task From_a_due_row_under_a_Household_Rule_everything_is_filled_and_every_Household_member_is_included()
    {
        var scene = await SceneAsync();
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));
        await StandingAsync(scene, scene.Elders, scene.Quin, scene.PellworthHousehold);
        var ruleId = await scene.Church.RuleIdAsync(ElderRule);

        var form = await FormAsync(scene, scene.OlgaLogin, LogStart.ForRow(scene.Dorothy, ruleId));

        var prefill = Assert.IsType<LogPrefill>(form.Prefill);
        Assert.Equal(scene.Dorothy, prefill.Visitee.PersonId);
        Assert.Equal("Pellworth", prefill.Visitee.HouseholdName);
        Assert.Equal([scene.Clement], prefill.OtherMembers.Select(m => m.PersonId));
        Assert.Equal([scene.Clement], prefill.IncludedPersonIds);
        Assert.Equal(scene.Quin, prefill.CaregiverId);
        Assert.Equal(await scene.Church.KindIdAsync("Visit"), prefill.KindId);
        Assert.Equal(await scene.Church.ReasonIdAsync("Elder visit"), prefill.ReasonId);
        Assert.Equal(Today, prefill.Date);
        Assert.Equal(Outcome.Completed, prefill.Outcome);
        Assert.Equal(ruleId, prefill.RuleId);
        Assert.Null(prefill.ArrivalFace);
        Assert.Null(prefill.DepartureFace);
    }

    [Fact]
    public async Task From_a_Household_row_with_no_Person_the_Visitee_is_the_Households_first_Person_and_everyone_is_included()
    {
        var scene = await SceneAsync();
        var ruleId = await scene.Church.RuleIdAsync(ElderRule);

        var prefill = (await FormAsync(scene, scene.QuinLogin, LogStart.ForHouseholdRow(scene.PellworthHousehold, ruleId))).Prefill!;

        Assert.Equal(scene.Dorothy, prefill.Visitee.PersonId);
        Assert.Equal([scene.Clement], prefill.IncludedPersonIds);
        Assert.Equal(ruleId, prefill.RuleId);
        await Assert.ThrowsAsync<InvalidConnectionException>(() => FormAsync(scene, scene.QuinLogin, LogStart.ForHouseholdRow(9999, ruleId)));
    }

    [Fact]
    public async Task From_a_due_row_the_Team_is_the_Rules_and_no_Teams_are_offered_to_choose_from()
    {
        var scene = await SceneAsync();
        var ruleId = await scene.Church.RuleIdAsync(ElderRule);

        var prefill = (await FormAsync(scene, scene.QuinLogin, LogStart.ForRow(scene.Dorothy, ruleId))).Prefill!;

        Assert.Equal(scene.Elders, prefill.TeamId);
        Assert.True(prefill.TeamIsFixed);
        Assert.Empty(prefill.TeamChoices);
    }

    [Fact]
    public async Task From_a_due_row_under_a_Person_Rule_no_other_members_are_included()
    {
        var scene = await SceneAsync();
        var ruleId = await HomeBoundAsync(scene, scene.Dorothy);

        var prefill = (await FormAsync(scene, scene.PimLogin, LogStart.ForRow(scene.Dorothy, ruleId))).Prefill!;

        Assert.Equal([scene.Clement], prefill.OtherMembers.Select(m => m.PersonId));
        Assert.Empty(prefill.IncludedPersonIds);
        Assert.Equal(await scene.Church.ReasonIdAsync("We Care"), prefill.ReasonId);
        Assert.Equal(scene.Committee, prefill.TeamId);
    }

    [Fact]
    public async Task A_Household_of_one_has_no_other_members()
    {
        var scene = await SceneAsync();

        var prefill = (await FormAsync(scene, scene.QuinLogin, LogStart.ForPerson(scene.Mabel))).Prefill!;

        Assert.Empty(prefill.OtherMembers);
    }

    [Fact]
    public async Task With_an_assigned_Caregiver_that_Caregiver_is_the_default_and_with_none_the_signed_in_Caregiver_is()
    {
        var scene = await SceneAsync();
        var ruleId = await HomeBoundAsync(scene, scene.Mabel);
        await AssignAsync(scene, scene.Quin, ruleId: ruleId, personId: scene.Mabel);

        var assigned = (await FormAsync(scene, scene.PimLogin, LogStart.ForRow(scene.Mabel, ruleId))).Prefill!;
        var unassigned = (await FormAsync(scene, scene.PimLogin, LogStart.ForRow(scene.Dorothy, await HomeBoundAsync(scene, scene.Dorothy)))).Prefill!;

        Assert.Equal(scene.Quin, assigned.CaregiverId);
        Assert.Equal(scene.Pim, unassigned.CaregiverId);
    }

    [Fact]
    public async Task An_assigned_Caregiver_the_caller_may_not_log_for_is_not_the_default_and_the_caller_is()
    {
        var scene = await SceneAsync();
        var ruleId = await HomeBoundAsync(scene, scene.Mabel);
        await AssignAsync(scene, scene.Pim, ruleId: ruleId, personId: scene.Mabel);

        var prefill = (await FormAsync(scene, scene.QuinLogin, LogStart.ForRow(scene.Mabel, ruleId))).Prefill!;

        Assert.Equal(scene.Quin, prefill.CaregiverId);
    }

    [Fact]
    public async Task From_a_Need_the_Kind_is_Visit_the_Reason_is_the_Needs_and_the_Team_is_the_Needs()
    {
        var scene = await SceneAsync();
        var needId = await AddNeedAsync(scene.Church, scene.Mabel, scene.Committee, "Hospital", Today.AddDays(-2));

        var prefill = (await FormAsync(scene, scene.PimLogin, LogStart.ForNeed(needId))).Prefill!;

        Assert.Equal(scene.Mabel, prefill.Visitee.PersonId);
        Assert.Equal(await scene.Church.KindIdAsync("Visit"), prefill.KindId);
        Assert.Equal(await scene.Church.ReasonIdAsync("Hospital"), prefill.ReasonId);
        Assert.Equal(needId, prefill.NeedId);
        Assert.Equal(scene.Committee, prefill.TeamId);
        Assert.True(prefill.TeamIsFixed);
        Assert.Empty(prefill.IncludedPersonIds);
    }

    [Fact]
    public async Task From_a_Person_with_no_row_the_Caregiver_is_the_signed_in_user_the_Kind_is_Visit_the_Outcome_is_Completed_and_the_date_is_today()
    {
        var scene = await SceneAsync();
        var outsider = await scene.Church.AddPersonAsync("Ivor", "Fenwick", status: "Inactive");

        var prefill = (await FormAsync(scene, scene.RueLogin, LogStart.ForPerson(outsider))).Prefill!;

        Assert.Equal(scene.Rue, prefill.CaregiverId);
        Assert.Equal(await scene.Church.KindIdAsync("Visit"), prefill.KindId);
        Assert.Equal(Outcome.Completed, prefill.Outcome);
        Assert.Equal(Today, prefill.Date);
        Assert.Null(prefill.RuleId);
        Assert.Null(prefill.NeedId);
    }

    [Fact]
    public async Task The_default_Kind_is_still_chosen_after_a_church_renames_Visit()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            // Moved down the list as well, so the first Kind is not the Visit by chance.
            var visit = await context.Kinds.SingleAsync(k => k.Name == "Visit");
            visit.Name = "Home visit";
            visit.SortOrder = 10;
            await context.SaveChangesAsync();
        }
        var outsider = await scene.Church.AddPersonAsync("Ivor", "Fenwick", status: "Inactive");

        var prefill = (await FormAsync(scene, scene.RueLogin, LogStart.ForPerson(outsider))).Prefill!;

        Assert.Equal(await scene.Church.KindIdAsync("Home visit"), prefill.KindId);
    }

    [Fact]
    public async Task With_no_row_a_Caregiver_on_one_Team_has_it_chosen_and_one_on_two_Teams_is_offered_both_with_none_chosen()
    {
        var scene = await SceneAsync();
        var outsider = await scene.Church.AddPersonAsync("Ivor", "Fenwick", status: "Inactive");

        var one = (await FormAsync(scene, scene.RueLogin, LogStart.ForPerson(outsider))).Prefill!;
        var two = (await FormAsync(scene, scene.QuinLogin, LogStart.ForPerson(outsider))).Prefill!;

        Assert.Equal(scene.Pastor, one.TeamId);
        Assert.False(one.TeamIsFixed);
        Assert.Equal(scene.Pastor, Assert.Single(one.TeamChoices).TeamId);
        Assert.Null(two.TeamId);
        Assert.False(two.TeamIsFixed);
        Assert.Equal([scene.Elders, scene.Committee], two.TeamChoices.Select(t => t.TeamId).Order());
    }

    [Fact]
    public async Task From_a_Person_the_row_used_is_one_assigned_to_the_user_before_the_Persons_most_urgent_row()
    {
        var scene = await SceneAsync();
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));
        var homeBound = await HomeBoundAsync(scene, scene.Mabel);
        await AssignAsync(scene, scene.Pim, ruleId: homeBound, personId: scene.Mabel);

        var assignedToPim = (await FormAsync(scene, scene.PimLogin, LogStart.ForPerson(scene.Mabel))).Prefill!;
        var mostUrgent = (await FormAsync(scene, scene.RueLogin, LogStart.ForPerson(scene.Mabel))).Prefill!;

        Assert.Equal(homeBound, assignedToPim.RuleId);
        Assert.Equal(await scene.Church.RuleIdAsync(ElderRule), mostUrgent.RuleId);
    }

    [Fact]
    public async Task From_nothing_there_is_no_Visitee_and_the_callers_own_due_Persons_are_listed_most_urgent_first_with_no_Person_twice()
    {
        var scene = await SceneAsync();
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));
        var homeBound = await HomeBoundAsync(scene, scene.Mabel);
        await StandingAsync(scene, scene.Elders, scene.Quin, scene.PellworthHousehold);
        await StandingAsync(scene, scene.Elders, scene.Quin, (await MabelHouseholdAsync(scene)));
        await AssignAsync(scene, scene.Quin, ruleId: homeBound, personId: scene.Mabel);
        var needId = await AddNeedAsync(scene.Church, scene.Mabel, scene.Committee, "Need", Today.AddDays(-1));
        await AssignAsync(scene, scene.Quin, needId: needId);

        var form = await FormAsync(scene, scene.QuinLogin, LogStart.Empty);

        Assert.Null(form.Prefill);
        var due = form.YourDue;
        Assert.Equal(due.Select(d => d.PersonId).Distinct().Count(), due.Count);
        Assert.Equal(scene.Mabel, due[0].PersonId);
        Assert.Equal(needId, due[0].NeedId);
        Assert.Null(due[0].State);
        Assert.Equal("We Care Committee", due[0].TeamName);
        Assert.Contains(due, d => d.HouseholdName == "Pellworth" && d.State == CareState.Overdue && d.DaysUntilDue < 0);
    }

    private static async Task<int> MabelHouseholdAsync(LogScene scene)
    {
        await using var context = scene.Church.Context();
        return await context.Persons.Where(p => p.Id == scene.Mabel).Select(p => p.HouseholdId).SingleAsync();
    }

    [Fact]
    public async Task A_Caregiver_with_nothing_due_has_an_empty_list()
    {
        var scene = await SceneAsync();

        var form = await FormAsync(scene, scene.RueLogin, LogStart.Empty);

        Assert.Empty(form.YourDue);
    }

    [Fact]
    public async Task The_record_says_whether_Notes_are_on()
    {
        var scene = await SceneAsync();
        var off = await FormAsync(scene, scene.QuinLogin, LogStart.Empty);
        await using (var context = scene.Church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == scene.Church.Id)).NotesEnabled = true;
            await context.SaveChangesAsync();
        }

        var on = await FormAsync(scene, scene.QuinLogin, LogStart.Empty);

        Assert.False(off.Choices.NotesEnabled);
        Assert.True(on.Choices.NotesEnabled);
        Assert.Equal(["Distressed", "Low", "Neutral", "Content", "Joyful"], on.Choices.MoodAnchors);
    }

    [Fact]
    public async Task A_retired_Kind_or_Reason_is_not_in_the_lists_and_an_added_Kind_is_with_its_picture_and_color()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            (await context.Kinds.SingleAsync(k => k.Name == "Message")).IsDeleted = true;
            (await context.Reasons.SingleAsync(r => r.Name == "Communion")).IsDeleted = true;
            context.Kinds.Add(new Kind { Name = "Meal", Picture = KindPicture.SpeechBubble, Color = KindColor.Olive, OffersMood = true, SortOrder = 9 });
            await context.SaveChangesAsync();
        }

        var choices = (await FormAsync(scene, scene.QuinLogin, LogStart.Empty)).Choices;

        Assert.DoesNotContain(choices.Kinds, k => k.Name == "Message");
        Assert.DoesNotContain(choices.Reasons, r => r.Label == "Communion");
        var meal = Assert.Single(choices.Kinds, k => k.Name == "Meal");
        Assert.Equal((KindPicture.SpeechBubble, KindColor.Olive, true), (meal.Picture, meal.Color, meal.OffersMood));
        Assert.Equal(["Visit", "Call", "Card", "Meal"], choices.Kinds.Select(k => k.Name));
    }

    [Fact]
    public async Task A_Sensitive_Reason_is_its_neutral_label_for_a_user_without_access_and_in_full_for_an_Admin()
    {
        var scene = await SceneAsync();
        var bereavement = await scene.Church.ReasonIdAsync("Bereavement");

        var viewer = (await FormAsync(scene, scene.QuinLogin, LogStart.Empty)).Choices.Reasons.Single(r => r.Id == bereavement);
        var admin = (await FormAsync(scene, scene.AdminLogin, LogStart.Empty)).Choices.Reasons.Single(r => r.Id == bereavement);

        Assert.Equal((LabelledItem.NeutralLabel, true), (viewer.Label, viewer.IsNeutral));
        Assert.Equal(("Bereavement", false), (admin.Label, admin.IsNeutral));
    }

    [Fact]
    public async Task A_caller_who_may_log_only_for_themselves_gets_only_themselves_a_Coordinator_gets_their_Teams_Caregivers_and_an_Admin_gets_everyone()
    {
        var scene = await SceneAsync();

        var self = (await FormAsync(scene, scene.RueLogin, LogStart.Empty)).Choices;
        var coordinator = (await FormAsync(scene, scene.OlgaLogin, LogStart.Empty)).Choices;
        var admin = (await FormAsync(scene, scene.AdminLogin, LogStart.Empty)).Choices;

        Assert.Equal([scene.Rue], self.Caregivers.SelectMany(g => g.Caregivers).Select(c => c.PersonId).Distinct());
        Assert.Equal(scene.Rue, self.CurrentPersonId);
        var eldersGroup = Assert.Single(coordinator.Caregivers);
        Assert.Equal(scene.Elders, eldersGroup.TeamId);
        Assert.Equal([scene.Olga, scene.Quin], eldersGroup.Caregivers.Select(c => c.PersonId).Order());
        Assert.Contains(eldersGroup.Caregivers, c => c.IsCurrentUser && c.PersonId == scene.Olga);
        Assert.Equal([scene.Olga, scene.Pim, scene.Quin, scene.Rue], admin.Caregivers.SelectMany(g => g.Caregivers).Select(c => c.PersonId).Distinct().Order());
        Assert.Equal([scene.Elders, scene.Committee], admin.Caregivers.SelectMany(g => g.Caregivers).First(c => c.PersonId == scene.Quin).Teams.Select(t => t.TeamId).Order());
    }

    [Fact]
    public async Task A_Viewer_who_is_not_a_Caregiver_is_refused_and_a_missing_Person_Rule_Need_or_Connection_is_invalid()
    {
        var scene = await SceneAsync();

        await Assert.ThrowsAsync<NotPermittedException>(() => FormAsync(scene, scene.SamLogin, LogStart.Empty));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => FormAsync(scene, scene.QuinLogin, LogStart.ForPerson(9999)));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => FormAsync(scene, scene.QuinLogin, LogStart.ForNeed(9999)));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => FormAsync(scene, scene.QuinLogin, LogStart.ForRow(scene.Mabel, 9999)));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => FormAsync(scene, scene.QuinLogin, LogStart.ForConnection(9999)));
    }

    [Fact]
    public async Task For_a_correction_the_Connections_saved_values_replace_the_defaults_and_only_someone_who_may_correct_it_gets_them()
    {
        var scene = await SceneAsync();
        var kind = await scene.Church.KindIdAsync("Call");
        var reason = await scene.Church.ReasonIdAsync("We Care");
        var saved = await As(scene.Church, scene.QuinLogin).GetRequiredService<ILogConnectionService>().LogAsync(new LogConnectionRequest(
            [scene.Dorothy, scene.Clement], scene.Quin, Today.AddDays(-3), kind, reason, Outcome.Attempted, null, null, null, null, null, scene.Committee));

        var prefill = (await FormAsync(scene, scene.QuinLogin, LogStart.ForConnection(saved.ConnectionId))).Prefill!;

        Assert.Equal(saved.ConnectionId, prefill.ConnectionId);
        Assert.Equal([scene.Dorothy, scene.Clement], new[] { prefill.Visitee.PersonId }.Concat(prefill.IncludedPersonIds).Order());
        Assert.Equal((kind, reason, Today.AddDays(-3), Outcome.Attempted, scene.Quin), (prefill.KindId, prefill.ReasonId, prefill.Date, prefill.Outcome, prefill.CaregiverId));
        Assert.Equal(scene.Committee, prefill.TeamId);
        Assert.False(prefill.TeamIsFixed);
        await Assert.ThrowsAsync<NotPermittedException>(() => FormAsync(scene, scene.RueLogin, LogStart.ForConnection(saved.ConnectionId)));
    }
}
