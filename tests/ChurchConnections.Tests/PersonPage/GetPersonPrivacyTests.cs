using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.PersonPage;

/// <summary>What the Person page leaves out or replaces for a caller, by Role and by the Teams they coordinate (ADR 0006, ADR 0010).</summary>
public class GetPersonPrivacyTests : PersonPageTest
{
    private sealed record Scene(TestChurch Church, int Quin, int Eli, int Olga, int Pim, int Ivo, int QuinLogin, int EliLogin);

    /// <summary>
    /// Quin coordinates We Care Committee and Eli coordinates Elders, each with a Viewer Login. Olga has Home bound, which
    /// We Care's Rule selects on, and Pim shares her Household, which Elders' Rule covers. Ivo is Inactive, so no Rule
    /// covers him. Olga and Pim and Ivo each have the Sensitive Circumstance Grieving.
    /// </summary>
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        var eli = await church.AddPersonAsync("Eli", "Fenwick");
        var household = await church.AddHouseholdAsync("Ashdown");
        var olga = await church.AddPersonAsync("Olga", "Ashdown", household);
        var pim = await church.AddPersonAsync("Pim", "Ashdown", household);
        var ivo = await church.AddPersonAsync("Ivo", "Cole", status: "Inactive");
        await AddCaregiverAsync(church, "We Care Committee", quin, coordinator: true);
        await AddCaregiverAsync(church, "Elders", eli, coordinator: true);
        await AddCircumstanceAsync(church, olga, "Home bound");
        foreach (var person in new[] { olga, pim, ivo })
        {
            await AddCircumstanceAsync(church, person, "Grieving", review: Today.AddDays(30));
        }

        return new Scene(
            church, quin, eli, olga, pim, ivo,
            await AddLoginAsync(church, "quin@example.org", personId: quin),
            await AddLoginAsync(church, "eli@example.org", personId: eli));
    }

    private static string[] Names(PersonDetail page) => page.Circumstances.Select(c => c.Name).ToArray();

    [Fact]
    public async Task A_Sensitive_Circumstance_is_its_real_name_for_an_Admin_and_absent_for_a_Viewer_whose_Role_may_not_see_Circumstances()
    {
        var scene = await SceneAsync();

        var admin = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        var viewer = await PageAsync(await AsViewerAsync(scene.Church), scene.Olga);

        Assert.Contains("Grieving", Names(admin));
        Assert.DoesNotContain(admin.Circumstances, c => c.IsReplacement);
        Assert.Empty(viewer.Circumstances);
    }

    [Fact]
    public async Task With_the_Circumstance_field_open_to_the_Viewer_Role_a_Sensitive_one_is_still_the_neutral_label_until_Sensitive_items_are_opened_too()
    {
        var scene = await SceneAsync();
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);
        var viewer = await AsViewerAsync(scene.Church);

        var labelled = await PageAsync(viewer, scene.Olga);
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.SensitiveItems);
        var named = await PageAsync(await AsViewerAsync(scene.Church), scene.Olga);

        Assert.Contains(labelled.Circumstances, c => c.IsReplacement && c.Name == LabelledItem.NeutralLabel);
        Assert.DoesNotContain("Grieving", Names(labelled));
        Assert.Contains("Grieving", Names(named));
        Assert.Contains("Home bound", Names(named));
    }

    [Fact]
    public async Task A_Coordinator_whose_Role_is_Viewer_sees_a_Sensitive_Circumstance_by_name_for_a_Person_their_Teams_Rule_covers_or_whose_Household_it_covers()
    {
        var scene = await SceneAsync();

        var covered = await PageAsync(As(scene.Church, scene.QuinLogin), scene.Olga);
        var household = await PageAsync(As(scene.Church, scene.EliLogin), scene.Pim);

        Assert.Contains("Grieving", Names(covered));
        Assert.Contains("Grieving", Names(household));
    }

    [Fact]
    public async Task A_Coordinator_sees_a_Sensitive_Circumstance_and_Reason_by_name_for_a_Person_with_an_open_Need_on_their_Team_and_no_covering_Rule()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Ivo, "We Care Committee", "Bereavement", "Take a meal round");

        var page = await PageAsync(As(scene.Church, scene.QuinLogin), scene.Ivo);

        Assert.Empty(page.Rules);
        Assert.Contains("Grieving", Names(page));
        var need = Assert.Single(page.OpenNeeds);
        Assert.Equal("Bereavement", need.Reason!.Label);
        Assert.Equal("Take a meal round", need.Text);
    }

    [Fact]
    public async Task A_Coordinator_gets_the_neutral_labels_for_a_Person_on_none_of_their_Teams()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Ivo, "We Care Committee", "Bereavement", "Take a meal round");

        var elsewhere = await PageAsync(As(scene.Church, scene.EliLogin), scene.Ivo);
        var viewerOfOlga = await PageAsync(As(scene.Church, scene.QuinLogin), scene.Pim);

        Assert.Empty(elsewhere.Circumstances);
        var need = Assert.Single(elsewhere.OpenNeeds);
        Assert.Null(need.Text);
        Assert.Equal(LabelledItem.Replacement, need.Reason);
        Assert.Empty(viewerOfOlga.Circumstances);
    }

    [Fact]
    public async Task With_the_Team_Coordinator_column_closed_for_a_field_the_Coordinator_gets_only_what_their_Role_allows_for_it()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Bereavement", "Take a meal round");
        await CloseCoordinatorColumnAsync(scene.Church, BuiltInField.Circumstance);
        await CloseCoordinatorColumnAsync(scene.Church, BuiltInField.Reason);

        var page = await PageAsync(As(scene.Church, scene.QuinLogin), scene.Olga);

        Assert.Empty(page.Circumstances);
        var need = Assert.Single(page.OpenNeeds);
        Assert.Null(need.Text);
        Assert.Equal(LabelledItem.Replacement, need.Reason);
    }

    [Fact]
    public async Task A_Need_with_a_Sensitive_Reason_carries_its_text_and_Reason_for_a_user_with_access_and_the_neutral_label_without_the_text_for_one_without()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Bereavement", "Take a meal round");

        var admin = Assert.Single((await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds);
        var coordinator = Assert.Single((await PageAsync(As(scene.Church, scene.QuinLogin), scene.Olga)).OpenNeeds);
        var viewer = Assert.Single((await PageAsync(await AsViewerAsync(scene.Church), scene.Olga)).OpenNeeds);

        Assert.Equal(("Take a meal round", "Bereavement"), (admin.Text, admin.Reason!.Label));
        Assert.Equal(("Take a meal round", "Bereavement"), (coordinator.Text, coordinator.Reason!.Label));
        Assert.Null(viewer.Text);
        Assert.Equal(LabelledItem.NeutralLabel, viewer.Reason!.Label);
        Assert.True(viewer.Reason.IsReplacement);
    }

    [Fact]
    public async Task A_Need_whose_Reason_is_not_Sensitive_keeps_its_text_for_a_Viewer_who_may_not_see_Reasons()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Hospital", "Bring the post");

        var need = Assert.Single((await PageAsync(await AsViewerAsync(scene.Church), scene.Olga)).OpenNeeds);

        Assert.Equal("Bring the post", need.Text);
        Assert.Null(need.Reason);
    }

    [Fact]
    public async Task A_Viewer_who_coordinates_no_Team_gets_the_neutral_labels_and_the_real_values_once_an_Admin_opens_the_fields_to_the_Viewer_Role()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Bereavement", "Take a meal round");
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Reason);

        var closed = await PageAsync(await AsViewerAsync(scene.Church), scene.Olga);
        Assert.Contains(closed.Circumstances, c => c.IsReplacement);
        Assert.Null(Assert.Single(closed.OpenNeeds).Text);

        await OpenFieldToViewerAsync(scene.Church, BuiltInField.SensitiveItems);
        var open = await PageAsync(await AsViewerAsync(scene.Church), scene.Olga);
        Assert.Contains("Grieving", Names(open));
        Assert.Equal("Take a meal round", Assert.Single(open.OpenNeeds).Text);
    }

    [Fact]
    public async Task A_Custom_field_hidden_from_a_Role_is_absent_from_the_record_and_from_the_count_for_that_Role_and_present_for_an_Admin()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            var hymn = new CustomFieldDefinition { Name = "Favorite hymn", DataType = CustomFieldDataType.Text };
            var allergy = new CustomFieldDefinition { Name = "Allergies", DataType = CustomFieldDataType.Text };
            context.CustomFieldDefinitions.AddRange(hymn, allergy);
            await context.SaveChangesAsync();
            context.CustomFieldValues.AddRange(
                new CustomFieldValue { PersonId = scene.Olga, CustomFieldDefinitionId = hymn.Id, Value = "Abide with me" },
                new CustomFieldValue { PersonId = scene.Olga, CustomFieldDefinitionId = allergy.Id, Value = "Nuts" });
            var viewer = await context.Roles.SingleAsync(r => r.Name == "Viewer");
            context.FieldPrivacies.Add(new FieldPrivacy
            {
                CustomFieldDefinitionId = hymn.Id,
                Roles = [new FieldPrivacyRole { RoleId = viewer.Id }],
            });
            await context.SaveChangesAsync();
        }

        var admin = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        var viewerPage = await PageAsync(await AsViewerAsync(scene.Church), scene.Olga);

        Assert.Equal(["Allergies", "Favorite hymn"], admin.CustomFields.Select(f => f.Name));
        var only = Assert.Single(viewerPage.CustomFields);
        Assert.Equal(("Favorite hymn", "Abide with me"), (only.Name, only.Value));
    }

    [Fact]
    public async Task A_Viewers_record_says_they_may_not_edit_and_carries_no_form_options()
    {
        var scene = await SceneAsync();

        var page = await PageAsync(await AsViewerAsync(scene.Church), scene.Olga);

        Assert.Equal(new PersonPermissions(false, false, false, false, false), page.Permissions);
        Assert.Empty(page.Options.CircumstanceTypes);
        Assert.Empty(page.Options.NeedTeams);
        Assert.Empty(page.Options.Reasons);
        Assert.Empty(page.Options.Caregivers);
        Assert.Empty(page.Options.MembershipStatuses);
    }

    [Fact]
    public async Task A_Caregiver_with_a_Login_who_coordinates_no_Team_may_log_and_nothing_else()
    {
        var scene = await SceneAsync();
        var caregiver = await scene.Church.AddPersonAsync("Cal", "Dunmere");
        await AddCaregiverAsync(scene.Church, "Elders", caregiver);
        var login = await AddLoginAsync(scene.Church, "cal@example.org", personId: caregiver);

        var page = await PageAsync(As(scene.Church, login), scene.Olga);

        Assert.Equal(new PersonPermissions(true, false, false, false, false), page.Permissions);
    }

    [Fact]
    public async Task A_Coordinators_record_offers_only_their_Teams_marks_only_their_Teams_Needs_closable_and_says_they_may_not_set_the_Membership_status()
    {
        var scene = await SceneAsync();
        var mine = await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Hospital", "Bring the post");
        var theirs = await AddNeedAsync(scene.Church, scene.Olga, "Elders", "Hospital", "Ring the elders");

        var page = await PageAsync(As(scene.Church, scene.QuinLogin), scene.Olga);

        Assert.Equal(new PersonPermissions(true, true, true, true, false), page.Permissions);
        Assert.Equal(["We Care Committee"], page.Options.NeedTeams.Select(t => t.Name));
        Assert.True(page.OpenNeeds.Single(n => n.NeedId == mine).CanClose);
        Assert.False(page.OpenNeeds.Single(n => n.NeedId == theirs).CanClose);
        Assert.Empty(page.Options.MembershipStatuses);
        Assert.NotEmpty(page.Options.Reasons);
        Assert.NotEmpty(page.Options.CircumstanceTypes);
        Assert.DoesNotContain(page.Options.Caregivers, c => c.Id == scene.Olga);
        Assert.Contains(page.Options.Caregivers, c => c.Id == scene.Eli);
    }

    [Fact]
    public async Task An_Admins_record_offers_every_Team_every_Need_closable_and_the_Membership_statuses()
    {
        var scene = await SceneAsync();
        await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Hospital", "Bring the post");
        await AddNeedAsync(scene.Church, scene.Olga, "Elders", "Hospital", "Ring the elders");

        var page = await PageAsync(AsAdmin(scene.Church), scene.Olga);

        Assert.Equal(new PersonPermissions(true, true, true, true, true), page.Permissions);
        Assert.Equal(3, page.Options.NeedTeams.Count);
        Assert.All(page.OpenNeeds, n => Assert.True(n.CanClose));
        Assert.Equal(6, page.Options.MembershipStatuses.Count);
    }

    [Fact]
    public async Task The_Add_form_leaves_out_the_Circumstance_types_the_Person_already_has()
    {
        var scene = await SceneAsync();

        var options = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Options.CircumstanceTypes.Select(t => t.Name).ToList();

        Assert.DoesNotContain("Home bound", options);
        Assert.DoesNotContain("Grieving", options);
        Assert.Contains("In hospital", options);
    }

    [Fact]
    public async Task A_Needs_text_in_the_As_a_Caregiver_list_is_withheld_with_its_neutral_label_when_the_Reason_is_Sensitive_and_the_caller_has_no_access()
    {
        var scene = await SceneAsync();
        var need = await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Bereavement", "Lost her husband");
        await using (var context = scene.Church.Context())
        {
            context.Assignments.Add(new Domain.CareList.Assignment { CaregiverId = scene.Quin, NeedId = need, MadeOn = Today, MadeByLoginId = scene.Church.AdminLoginId });
            await context.SaveChangesAsync();
        }

        var viewer = await PageAsync(await AsViewerAsync(scene.Church), scene.Quin);
        var admin = await PageAsync(AsAdmin(scene.Church), scene.Quin);

        var withheld = Assert.Single(viewer.AsCaregiver!.Assignments);
        Assert.Null(withheld.NeedText);
        Assert.True(withheld.NeedReason!.IsReplacement);
        var shown = Assert.Single(admin.AsCaregiver!.Assignments);
        Assert.Equal("Lost her husband", shown.NeedText);
    }

    [Fact]
    public async Task A_Coordinator_is_not_offered_a_Sensitive_Circumstance_type_for_a_Person_they_may_not_see_it_for_and_cannot_add_it()
    {
        var scene = await SceneAsync();
        var grieving = await scene.Church.CircumstanceTypeIdAsync("Grieving");

        // Ivo is on none of Eli's Teams, and Olga's Household is covered by Elders' Rule.
        var elsewhere = (await PageAsync(As(scene.Church, scene.EliLogin), scene.Ivo)).Options.CircumstanceTypes.Select(t => t.Name).ToList();
        var covered = (await PageAsync(As(scene.Church, scene.EliLogin), scene.Pim)).Options.CircumstanceTypes.Select(t => t.Name).ToList();
        var outcome = await As(scene.Church, scene.EliLogin).GetRequiredService<IAddCircumstanceService>().AddAsync(scene.Ivo, grieving);

        Assert.DoesNotContain("Grieving", elsewhere);
        Assert.Contains("In hospital", elsewhere);
        Assert.Equal(PersonEditOutcome.NotFound, outcome);
    }

    [Fact]
    public async Task Adding_a_Circumstance_the_Person_has_but_the_caller_may_not_see_says_nothing_and_adds_nothing()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Ivo, "Home bound");
        var homeBound = await scene.Church.CircumstanceTypeIdAsync("Home bound");

        // Eli coordinates none of Ivo's Teams and the Viewer Role may not see Circumstances: the Circumstance is hidden.
        var outcome = await As(scene.Church, scene.EliLogin).GetRequiredService<IAddCircumstanceService>().AddAsync(scene.Ivo, homeBound);
        var again = await As(scene.Church, scene.EliLogin).GetRequiredService<IAddCircumstanceService>().AddAsync(scene.Ivo, await scene.Church.CircumstanceTypeIdAsync("In hospital"));

        Assert.NotEqual(PersonEditOutcome.AlreadyHeld, outcome);
        Assert.Equal(PersonEditOutcome.Done, again);
        var held = (await PageAsync(AsAdmin(scene.Church), scene.Ivo)).Circumstances.Select(c => c.Name).ToList();
        Assert.Equal(1, held.Count(n => n == "Home bound"));
    }
}
