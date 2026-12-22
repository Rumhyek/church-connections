using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;

namespace ChurchConnections.Tests.People;

/// <summary>The More filters groups (Membership status, Circumstance, Team), how groups combine, and privacy on them.</summary>
public class PeopleListMoreFilterTests : PeopleTest
{
    private sealed record Scene(TestChurch Church, int Ada, int Bram, int Cleo, int Dana, int Eli, int Fay, int Gus, int Visiting, int Helping, int Hospital, int HomeBound, int Grieving);

    /// <summary>
    /// Ada (Member, Home bound), Bram (Member), Cleo (attender, In hospital), Dana (Child, Grieving which is Sensitive),
    /// Eli (Member, on the Visiting Team), Fay (Member, on both Teams), Gus (attender, Home bound).
    /// </summary>
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var quill = await church.AddHouseholdAsync("Quill");
        var ada = await church.AddPersonAsync("Ada", "Quill", quill);
        var bram = await church.AddPersonAsync("Bram", "Quill", quill);
        var cleo = await church.AddPersonAsync("Cleo", "Marsh", status: "Regular attender");
        var dana = await church.AddPersonAsync("Dana", "Fenwick", status: "Child");
        var eli = await church.AddPersonAsync("Eli", "Garrow");
        var fay = await church.AddPersonAsync("Fay", "Hollis");
        var gus = await church.AddPersonAsync("Gus", "Ivory", status: "Regular attender");
        var visiting = await church.AddTeamAsync("Visiting", TeamType.Standing, eli, fay);
        var helping = await church.AddTeamAsync("Helping", TeamType.Committee, fay);
        await AddCircumstanceAsync(church, ada, "Home bound");
        await AddCircumstanceAsync(church, gus, "Home bound");
        await AddCircumstanceAsync(church, cleo, "In hospital");
        await AddCircumstanceAsync(church, dana, "Grieving");
        return new Scene(church, ada, bram, cleo, dana, eli, fay, gus, visiting, helping,
            await church.CircumstanceTypeIdAsync("In hospital"), await church.CircumstanceTypeIdAsync("Home bound"), await church.CircumstanceTypeIdAsync("Grieving"));
    }

    private static ISet<int> Ids(params int[] ids) => ids.ToHashSet();

    [Fact]
    public async Task A_Membership_status_chip_lists_Persons_with_that_status_and_two_chips_list_either()
    {
        var scene = await SceneAsync();
        var child = await scene.Church.MembershipStatusIdAsync("Child");
        var attender = await scene.Church.MembershipStatusIdAsync("Regular attender");

        Assert.Equal(["Dana Fenwick"], MatchingNames(await ListAsAdminAsync(scene.Church, new PeopleListQuery(MembershipStatusIds: Ids(child).ToHashSet()))));
        Assert.Equal(["Cleo Marsh", "Dana Fenwick", "Gus Ivory"], MatchingNames(await ListAsAdminAsync(scene.Church, new PeopleListQuery(MembershipStatusIds: Ids(child, attender).ToHashSet()))));
    }

    [Fact]
    public async Task A_Circumstance_chip_lists_Persons_with_that_current_Circumstance_and_each_row_shows_its_Circumstances()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet()));
        var both = await ListAsAdminAsync(scene.Church, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.HomeBound, scene.Hospital).ToHashSet()));

        Assert.Equal(["Ada Quill", "Gus Ivory"], MatchingNames(list));
        Assert.Equal(["Home bound"], list.Households.Single(h => h.Name == "Quill").Members.Single(m => m.PersonId == scene.Ada).Circumstances.Select(c => c.Label).ToArray());
        Assert.Equal(["Ada Quill", "Cleo Marsh", "Gus Ivory"], MatchingNames(both));
    }

    [Fact]
    public async Task A_Team_chip_lists_that_Teams_Caregivers_and_each_row_names_the_pressed_Teams_it_is_a_Caregiver_on()
    {
        var scene = await SceneAsync();

        var visiting = await ListAsAdminAsync(scene.Church, new PeopleListQuery(TeamIds: Ids(scene.Visiting).ToHashSet()));
        var helping = await ListAsAdminAsync(scene.Church, new PeopleListQuery(TeamIds: Ids(scene.Helping).ToHashSet()));
        var either = await ListAsAdminAsync(scene.Church, new PeopleListQuery(TeamIds: Ids(scene.Visiting, scene.Helping).ToHashSet()));

        Assert.Equal(["Eli Garrow", "Fay Hollis"], MatchingNames(visiting));
        Assert.Equal(["Fay Hollis"], MatchingNames(helping));
        Assert.Equal(["Eli Garrow", "Fay Hollis"], MatchingNames(either));
        var members = either.Households.SelectMany(h => h.Members).ToDictionary(m => m.PersonId);
        Assert.Equal(["Helping", "Visiting"], members[scene.Fay].CaregiverOnTeamNames.Order().ToArray());
        Assert.Equal(["Visiting"], members[scene.Eli].CaregiverOnTeamNames.ToArray());
        Assert.Empty((await ListAsAdminAsync(scene.Church)).Households.SelectMany(h => h.Members).SelectMany(m => m.CaregiverOnTeamNames));
    }

    [Fact]
    public async Task Chips_in_different_groups_must_all_hold_and_the_search_must_hold_too()
    {
        var scene = await SceneAsync();
        var member = await scene.Church.MembershipStatusIdAsync("Member");
        var attender = await scene.Church.MembershipStatusIdAsync("Regular attender");

        var homeBoundMember = await ListAsAdminAsync(scene.Church, new PeopleListQuery(MembershipStatusIds: Ids(member).ToHashSet(), CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet()));
        var homeBoundEither = await ListAsAdminAsync(scene.Church, new PeopleListQuery(MembershipStatusIds: Ids(member, attender).ToHashSet(), CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet()));
        var searched = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "gus", MembershipStatusIds: Ids(member, attender).ToHashSet(), CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet()));
        var none = await ListAsAdminAsync(scene.Church, new PeopleListQuery(TeamIds: Ids(scene.Helping).ToHashSet(), CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet()));

        Assert.Equal(["Ada Quill"], MatchingNames(homeBoundMember));
        Assert.Equal(["Ada Quill", "Gus Ivory"], MatchingNames(homeBoundEither));
        Assert.Equal(["Gus Ivory"], MatchingNames(searched));
        Assert.Empty(none.Households);
    }

    [Fact]
    public async Task A_state_chip_and_a_Circumstance_chip_together_list_only_Persons_with_both()
    {
        var scene = await SceneAsync();

        // Cleo is an attender In hospital, so the weekly hospital Rule covers her and nothing else does.
        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(States: new HashSet<CareState> { CareState.Current }, CircumstanceTypeIds: Ids(scene.Hospital).ToHashSet()));

        Assert.Equal(["Cleo Marsh"], MatchingNames(list));
    }

    [Fact]
    public async Task A_Role_that_cannot_see_Circumstances_gets_none_on_any_row_and_no_Circumstance_chip_or_Up_for_review_match()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Bram, "Recovering from surgery", reviewInDays: 1);
        var viewer = await AddViewerAsync(scene.Church);

        var list = await ListAsync(scene.Church, viewer);
        var review = await ListAsync(scene.Church, viewer, new PeopleListQuery(AttentionFilters: new HashSet<PeopleAttentionFilter> { PeopleAttentionFilter.UpForReview }));

        Assert.All(list.Households.SelectMany(h => h.Members), m => Assert.Empty(m.Circumstances));
        Assert.Empty(review.Households);
        await Assert.ThrowsAsync<NotPermittedException>(() => ListAsync(scene.Church, viewer, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet())));
        Assert.Equal(7, list.PersonCount);
    }

    [Fact]
    public async Task A_Role_that_sees_Circumstances_but_not_Sensitive_ones_gets_the_neutral_label_and_cannot_filter_on_that_type()
    {
        var scene = await SceneAsync();
        await OpenCircumstancesToViewerAsync(scene.Church, includingSensitive: false);
        var viewer = await AddViewerAsync(scene.Church);

        var list = await ListAsync(scene.Church, viewer);
        var dana = list.Households.SelectMany(h => h.Members).Single(m => m.PersonId == scene.Dana);
        var ada = list.Households.SelectMany(h => h.Members).Single(m => m.PersonId == scene.Ada);

        var circumstance = Assert.Single(dana.Circumstances);
        Assert.Equal((LabelledItem.NeutralLabel, true), (circumstance.Label, circumstance.IsReplacement));
        Assert.Equal("Home bound", Assert.Single(ada.Circumstances).Label);
        Assert.Equal(["Ada Quill", "Gus Ivory"], MatchingNames(await ListAsync(scene.Church, viewer, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.HomeBound).ToHashSet()))));
        await Assert.ThrowsAsync<NotPermittedException>(() => ListAsync(scene.Church, viewer, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.Grieving).ToHashSet())));
    }

    [Fact]
    public async Task A_Role_with_access_to_Sensitive_items_sees_the_name_and_may_filter_on_it()
    {
        var scene = await SceneAsync();
        await OpenCircumstancesToViewerAsync(scene.Church, includingSensitive: true);
        var viewer = await AddViewerAsync(scene.Church);

        var list = await ListAsync(scene.Church, viewer, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.Grieving).ToHashSet()));

        Assert.Equal(["Dana Fenwick"], MatchingNames(list));
        Assert.Equal("Grieving", list.Households.Single().Members.Single().Circumstances.Single().Label);
    }

    [Fact]
    public async Task The_Admin_may_filter_on_a_Sensitive_type_and_sees_its_name()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(CircumstanceTypeIds: Ids(scene.Grieving).ToHashSet()));

        Assert.Equal(["Dana Fenwick"], MatchingNames(list));
        Assert.False(list.Households.Single().Members.Single().Circumstances.Single().IsReplacement);
    }

    [Fact]
    public async Task A_Coordinator_sees_Circumstances_in_full_only_for_Persons_on_their_Teams_through_the_Team_Coordinator_column()
    {
        var scene = await SceneAsync();
        var coordinatorOfDana = await scene.Church.AddPersonAsync("Cora", "Coord", status: "Inactive");
        await scene.Church.AddTeamAsync("Dana's Team", TeamType.Standing, coordinatorOfDana);
        var login = await AddLoginAsync(scene.Church, "cora@example.org", personId: coordinatorOfDana);
        await AddRuleAsync(scene.Church, "Children monthly", await scene.Church.TeamIdAsync("Dana's Team"), coveredStatus: "Child");

        var members = (await ListAsync(scene.Church, login)).Households.SelectMany(h => h.Members).ToDictionary(m => m.PersonId);

        Assert.Equal("Grieving", Assert.Single(members[scene.Dana].Circumstances).Label);
        Assert.Empty(members[scene.Ada].Circumstances);
    }
}
