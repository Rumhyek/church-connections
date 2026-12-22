using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.People;

/// <summary>The attention chips and the state chips of the People list.</summary>
public class PeopleListFilterTests : PeopleTest
{
    private sealed record Scene(TestChurch Church, int Ada, int Bram, int Cleo, int Dana, int Eli, int Fay, int Hal);

    /// <summary>
    /// Ada (Member) and Bram (Child) share the Quill Household, so the church's yearly Household Rule covers both and a
    /// Rule for Children is Overdue for Bram. Cleo is an Overdue Child, Dana a Due soon Child, Eli a Current Child, Fay a
    /// regular attender no Rule covers, and Hal is inactive.
    /// </summary>
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var carer = await church.AddPersonAsync("Carl", "Carer", status: "Inactive");
        var team = await church.AddTeamAsync("Test Team", TeamType.Standing, carer);
        await AddRuleAsync(church, "Children monthly", team, intervalDays: 30, coveredStatus: "Child");

        var quill = await church.AddHouseholdAsync("Quill");
        var ada = await church.AddPersonAsync("Ada", "Quill", quill);
        var bram = await church.AddPersonAsync("Bram", "Quill", quill, "Child");
        var cleo = await church.AddPersonAsync("Cleo", "Marsh", status: "Child");
        var dana = await church.AddPersonAsync("Dana", "Fenwick", status: "Child");
        var eli = await church.AddPersonAsync("Eli", "Garrow", status: "Child");
        var fay = await church.AddPersonAsync("Fay", "Hollis", status: "Regular attender");
        var hal = await church.AddPersonAsync("Hal", "Ivory", status: "Inactive");
        await church.AddConnectionAsync(carer, team, Today.AddDays(-27), dana);
        await church.AddConnectionAsync(carer, team, Today.AddDays(-5), eli);
        return new Scene(church, ada, bram, cleo, dana, eli, fay, hal);
    }

    private static PeopleListQuery Attention(params PeopleAttentionFilter[] filters) => new(AttentionFilters: filters.ToHashSet());

    private static PeopleListQuery States(params CareState[] states) => new(States: states.ToHashSet());

    [Fact]
    public async Task A_Person_has_their_worst_state_across_their_own_Rules_and_their_Household_Rules()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church);

        var states = list.Households.SelectMany(h => h.Members).ToDictionary(m => m.Name, m => m.State);
        Assert.Equal(CareState.Current, states["Ada Quill"]);
        Assert.Equal(CareState.Overdue, states["Bram Quill"]);
        Assert.Equal(CareState.Overdue, states["Cleo Marsh"]);
        Assert.Equal(CareState.DueSoon, states["Dana Fenwick"]);
        Assert.Equal(CareState.Current, states["Eli Garrow"]);
        Assert.Null(states["Fay Hollis"]);
    }

    [Fact]
    public async Task A_Person_no_Rule_covers_is_Uncovered_and_has_no_state_and_Persons_who_are_covered_are_not()
    {
        var scene = await SceneAsync();

        var members = (await ListAsAdminAsync(scene.Church)).Households.SelectMany(h => h.Members).ToList();

        Assert.Equal(["Fay Hollis"], members.Where(m => m.IsUncovered).Select(m => m.Name).ToArray());
    }

    [Fact]
    public async Task The_Uncovered_chip_lists_exactly_the_Uncovered_Persons_and_marks_only_them()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.Uncovered));

        Assert.Equal(["Fay Hollis"], MatchingNames(list));
        Assert.Equal(1, list.HouseholdCount);
    }

    [Fact]
    public async Task The_Uncovered_chip_never_lists_a_Person_who_is_inactive_even_with_Include_inactive_on()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(AttentionFilters: new HashSet<PeopleAttentionFilter> { PeopleAttentionFilter.Uncovered }, IncludeInactive: true));

        Assert.Equal(["Fay Hollis"], MatchingNames(list));
    }

    [Fact]
    public async Task One_state_chip_lists_the_Persons_in_that_worst_state_and_two_state_chips_list_either()
    {
        var scene = await SceneAsync();

        Assert.Equal(["Bram Quill", "Cleo Marsh"], MatchingNames(await ListAsAdminAsync(scene.Church, States(CareState.Overdue))));
        Assert.Equal(["Dana Fenwick"], MatchingNames(await ListAsAdminAsync(scene.Church, States(CareState.DueSoon))));
        Assert.Equal(["Ada Quill", "Eli Garrow"], MatchingNames(await ListAsAdminAsync(scene.Church, States(CareState.Current))));
        Assert.Equal(["Bram Quill", "Cleo Marsh", "Dana Fenwick"], MatchingNames(await ListAsAdminAsync(scene.Church, States(CareState.Overdue, CareState.DueSoon))));
    }

    [Fact]
    public async Task A_Person_with_no_state_matches_no_state_chip_and_a_matching_member_brings_the_whole_Household()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, States(CareState.Current, CareState.DueSoon, CareState.Overdue));

        Assert.DoesNotContain("Fay Hollis", MatchingNames(list));
        Assert.Equal(5, list.PersonCount);

        var overdue = await ListAsAdminAsync(scene.Church, States(CareState.Overdue));
        var quill = overdue.Households.Single(h => h.Name == "Quill");
        Assert.Equal(2, quill.Members.Count);
        Assert.Equal(["Bram Quill"], quill.Members.Where(m => m.Matches).Select(m => m.Name).ToArray());
    }

    [Fact]
    public async Task Up_for_review_includes_a_review_date_7_days_away_and_one_that_has_passed_but_not_one_8_days_away()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Ada, "Recovering from surgery", reviewInDays: 7);
        await AddReviewableCircumstanceAsync(scene.Church, scene.Bram, "Recovering from surgery", reviewInDays: 8);
        await AddReviewableCircumstanceAsync(scene.Church, scene.Eli, "New baby", reviewInDays: -2);

        var list = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.UpForReview));

        Assert.Equal(["Ada Quill", "Eli Garrow"], MatchingNames(list));
    }

    [Fact]
    public async Task A_Circumstance_up_for_review_carries_its_review_date_and_whether_it_has_passed_and_an_ongoing_one_carries_none()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Ada, "Recovering from surgery", reviewInDays: 3);
        await AddReviewableCircumstanceAsync(scene.Church, scene.Bram, "Recovering from surgery", reviewInDays: 8);
        await AddReviewableCircumstanceAsync(scene.Church, scene.Eli, "New baby", reviewInDays: -2);
        await AddCircumstanceAsync(scene.Church, scene.Cleo, "Home bound");

        var members = (await ListAsAdminAsync(scene.Church)).Households.SelectMany(h => h.Members).ToDictionary(m => m.PersonId);

        var ada = Assert.Single(members[scene.Ada].Circumstances);
        Assert.Equal(("Recovering from surgery", Today.AddDays(3), false), (ada.Label, ada.ReviewDate, ada.ReviewDateHasPassed));
        var eli = Assert.Single(members[scene.Eli].Circumstances);
        Assert.Equal((Today.AddDays(-2), true), (eli.ReviewDate, eli.ReviewDateHasPassed));
        Assert.Null(Assert.Single(members[scene.Bram].Circumstances).ReviewDate);
        Assert.Null(Assert.Single(members[scene.Cleo].Circumstances).ReviewDate);
    }

    [Fact]
    public async Task Changing_the_churchs_review_lead_time_changes_what_is_up_for_review_and_nothing_else()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Bram, "Recovering from surgery", reviewInDays: 8);

        var before = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.UpForReview));
        await using (var context = scene.Church.Context())
        {
            var church = await context.Churches.SingleAsync(c => c.Id == scene.Church.Id);
            church.FineTuning = church.FineTuning with { CircumstanceReviewLeadDays = 14 };
            await context.SaveChangesAsync();
        }

        var after = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.UpForReview));

        Assert.Empty(before.Households);
        Assert.Equal(["Bram Quill"], MatchingNames(after));
    }

    [Fact]
    public async Task An_ended_or_not_yet_started_Circumstance_is_never_up_for_review_and_is_not_shown_as_current()
    {
        var scene = await SceneAsync();
        var typeId = await scene.Church.CircumstanceTypeIdAsync("New baby");
        await using (var context = scene.Church.Context())
        {
            context.Circumstances.Add(new Domain.People.Circumstance { PersonId = scene.Ada, CircumstanceTypeId = typeId, StartDate = Today.AddDays(-60), ReviewDate = Today.AddDays(1), EndDate = Today.AddDays(-1) });
            context.Circumstances.Add(new Domain.People.Circumstance { PersonId = scene.Bram, CircumstanceTypeId = typeId, StartDate = Today.AddDays(2), ReviewDate = Today.AddDays(30) });
            await context.SaveChangesAsync();
        }

        var list = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.UpForReview));
        var all = await ListAsAdminAsync(scene.Church);

        Assert.Empty(list.Households);
        Assert.All(all.Households.SelectMany(h => h.Members), m => Assert.Empty(m.Circumstances));
    }

    [Fact]
    public async Task Two_attention_chips_list_the_Persons_either_one_lists()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Ada, "Recovering from surgery", reviewInDays: 1);

        var list = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.Uncovered, PeopleAttentionFilter.UpForReview));

        Assert.Equal(["Ada Quill", "Fay Hollis"], MatchingNames(list));
    }

    [Fact]
    public async Task Flagged_by_Import_lists_the_flagged_Persons_for_an_Admin_with_the_text_of_each_flag()
    {
        var scene = await SceneAsync();
        await FlagAsync(scene.Church, scene.Dana, "Missing from the latest export");

        var list = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.FlaggedByImport));

        Assert.Equal(["Dana Fenwick"], MatchingNames(list));
        Assert.Equal("Missing from the latest export", list.Households.Single().Members.Single().ImportFlagText);
        Assert.Null((await ListAsAdminAsync(scene.Church)).Households.SelectMany(h => h.Members).Single(m => m.PersonId == scene.Eli).ImportFlagText);
    }

    [Fact]
    public async Task A_cleared_flag_no_longer_lists_the_Person()
    {
        var scene = await SceneAsync();
        await FlagAsync(scene.Church, scene.Dana, "Missing");
        await using (var context = scene.Church.Context())
        {
            (await context.ImportFlags.SingleAsync()).ClearedAt = Clock.GetUtcNow();
            await context.SaveChangesAsync();
        }

        Assert.Empty((await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.FlaggedByImport))).Households);
    }

    [Fact]
    public async Task A_flagged_Person_who_is_now_inactive_drops_out_of_the_Flagged_list_unless_Include_inactive_is_on()
    {
        var scene = await SceneAsync();
        await FlagAsync(scene.Church, scene.Hal, "Missing from the latest export");

        var off = await ListAsAdminAsync(scene.Church, Attention(PeopleAttentionFilter.FlaggedByImport));
        var on = await ListAsAdminAsync(scene.Church, new PeopleListQuery(AttentionFilters: new HashSet<PeopleAttentionFilter> { PeopleAttentionFilter.FlaggedByImport }, IncludeInactive: true));

        Assert.Empty(off.Households);
        Assert.Equal(["Hal Ivory"], MatchingNames(on));
    }

    [Fact]
    public async Task Anyone_but_an_Admin_who_asks_for_Flagged_by_Import_is_refused_and_never_receives_flag_text()
    {
        var scene = await SceneAsync();
        await FlagAsync(scene.Church, scene.Dana, "Missing from the latest export");
        var viewer = await AddViewerAsync(scene.Church);
        var custom = await AddLoginAsync(scene.Church, "custom@example.org", roleId: await AddCustomRoleAsync(scene.Church, "Seer", Permission.SeeCareLists, Permission.SeeInsights));

        foreach (var login in new[] { viewer, custom })
        {
            await Assert.ThrowsAsync<NotPermittedException>(() => ListAsync(scene.Church, login, Attention(PeopleAttentionFilter.FlaggedByImport)));
            var plain = await ListAsync(scene.Church, login);
            Assert.All(plain.Households.SelectMany(h => h.Members), m => Assert.Null(m.ImportFlagText));
        }
    }
}
