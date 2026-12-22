using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.People;

/// <summary>The counts on the People page's chips.</summary>
public class PeopleFiltersTests : PeopleTest
{
    private sealed record Scene(TestChurch Church, int Ada, int Bram, int Cleo, int Dana, int Eli, int Fay, int Gus, int Hal, int Visiting);

    /// <summary>
    /// Ada and Bram (Members, Quill), Cleo (attender, Home bound), Dana (Child, Grieving which is Sensitive), Eli and Fay
    /// (Members on the Visiting Team), Gus (attender with nothing, so Uncovered) and Hal (Moved away, Home bound, on the Team).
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
        var hal = await church.AddPersonAsync("Hal", "Jarrow", status: "Moved away");
        var visiting = await church.AddTeamAsync("Visiting", TeamType.Standing, eli, fay, hal);
        await AddCircumstanceAsync(church, cleo, "Home bound");
        await AddCircumstanceAsync(church, hal, "Home bound");
        await AddCircumstanceAsync(church, dana, "Grieving");
        return new Scene(church, ada, bram, cleo, dana, eli, fay, gus, hal, visiting);
    }

    private static int CountOf(IReadOnlyList<PeopleFilterChoice> choices, string label) => choices.Single(c => c.Label == label).PersonCount;

    private static HashSet<PeopleAttentionFilter> Only(PeopleAttentionFilter filter) => [filter];

    [Fact]
    public async Task Each_attention_count_is_the_number_of_Persons_its_chip_lists()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Ada, "Recovering from surgery", reviewInDays: 2);
        await AddReviewableCircumstanceAsync(scene.Church, scene.Bram, "New baby", reviewInDays: -1);
        await FlagAsync(scene.Church, scene.Cleo, "Changed in the Source system");
        await FlagAsync(scene.Church, scene.Dana, "Missing from the latest export");

        var filters = await FiltersAsAdminAsync(scene.Church);

        foreach (var (filter, count) in new[]
        {
            (PeopleAttentionFilter.Uncovered, filters.UncoveredCount),
            (PeopleAttentionFilter.UpForReview, filters.UpForReviewCount),
            (PeopleAttentionFilter.FlaggedByImport, filters.FlaggedByImportCount!.Value),
        })
        {
            var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(AttentionFilters: Only(filter)));
            Assert.Equal(list.PersonCount, count);
            Assert.True(count > 0);
        }
    }

    [Fact]
    public async Task Flagged_by_Import_is_counted_for_an_Admin_and_absent_for_every_other_Role()
    {
        var scene = await SceneAsync();
        await FlagAsync(scene.Church, scene.Cleo, "Changed in the Source system");
        var viewer = await AddViewerAsync(scene.Church);
        var custom = await AddLoginAsync(scene.Church, "custom@example.org", roleId: await AddCustomRoleAsync(scene.Church, "Seer", Permission.SeeCareLists));

        Assert.Equal(1, (await FiltersAsAdminAsync(scene.Church)).FlaggedByImportCount);
        Assert.Null((await FiltersAsync(scene.Church, viewer)).FlaggedByImportCount);
        Assert.Null((await FiltersAsync(scene.Church, custom)).FlaggedByImportCount);
    }

    [Fact]
    public async Task With_inactive_Persons_left_out_the_counts_cover_active_Persons_only_and_inactive_statuses_are_not_offered()
    {
        var scene = await SceneAsync();

        var filters = await FiltersAsAdminAsync(scene.Church);

        Assert.Equal(["Member", "Regular attender", "Child"], filters.MembershipStatuses.Select(s => s.Label).ToArray());
        Assert.Equal(4, CountOf(filters.MembershipStatuses, "Member"));
        Assert.Equal(2, CountOf(filters.MembershipStatuses, "Regular attender"));
        Assert.Equal(1, CountOf(filters.MembershipStatuses, "Child"));
        Assert.Equal(1, CountOf(filters.CircumstanceTypes, "Home bound"));
        Assert.Equal(2, CountOf(filters.Teams, "Visiting"));
    }

    [Fact]
    public async Task With_inactive_Persons_included_their_statuses_are_offered_and_the_counts_include_them()
    {
        var scene = await SceneAsync();

        var filters = await FiltersAsAdminAsync(scene.Church, includeInactive: true);

        Assert.Equal(["Member", "Regular attender", "Child", "Inactive", "Moved away", "Deceased"], filters.MembershipStatuses.Select(s => s.Label).ToArray());
        Assert.Equal(1, CountOf(filters.MembershipStatuses, "Moved away"));
        Assert.Equal(0, CountOf(filters.MembershipStatuses, "Deceased"));
        Assert.Equal(2, CountOf(filters.CircumstanceTypes, "Home bound"));
        Assert.Equal(3, CountOf(filters.Teams, "Visiting"));
    }

    [Fact]
    public async Task Each_More_filters_count_is_the_number_of_Persons_its_chip_lists()
    {
        var scene = await SceneAsync();
        var filters = await FiltersAsAdminAsync(scene.Church, includeInactive: true);

        foreach (var status in filters.MembershipStatuses)
        {
            var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(MembershipStatusIds: new HashSet<int> { status.Id }, IncludeInactive: true));
            Assert.Equal(list.PersonCount, status.PersonCount);
        }

        foreach (var type in filters.CircumstanceTypes)
        {
            var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(CircumstanceTypeIds: new HashSet<int> { type.Id }, IncludeInactive: true));
            Assert.Equal(list.PersonCount, type.PersonCount);
        }

        foreach (var team in filters.Teams)
        {
            var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(TeamIds: new HashSet<int> { team.Id }, IncludeInactive: true));
            Assert.Equal(list.PersonCount, team.PersonCount);
        }
    }

    [Fact]
    public async Task A_Sensitive_Circumstance_type_is_offered_to_an_Admin_and_absent_for_a_Role_without_access_to_it()
    {
        var scene = await SceneAsync();
        await OpenCircumstancesToViewerAsync(scene.Church, includingSensitive: false);
        var viewer = await AddViewerAsync(scene.Church);

        var admin = await FiltersAsAdminAsync(scene.Church);
        var restricted = await FiltersAsync(scene.Church, viewer);

        Assert.Equal(1, CountOf(admin.CircumstanceTypes, "Grieving"));
        Assert.DoesNotContain(restricted.CircumstanceTypes, t => t.Label == "Grieving");
        Assert.Equal(1, CountOf(restricted.CircumstanceTypes, "Home bound"));
    }

    [Fact]
    public async Task A_Role_that_cannot_see_Circumstances_is_offered_no_Circumstance_chips_and_counts_nothing_up_for_review()
    {
        var scene = await SceneAsync();
        await AddReviewableCircumstanceAsync(scene.Church, scene.Ada, "Recovering from surgery", reviewInDays: 2);
        var viewer = await AddViewerAsync(scene.Church);

        var filters = await FiltersAsync(scene.Church, viewer);

        Assert.Empty(filters.CircumstanceTypes);
        Assert.Equal(0, filters.UpForReviewCount);
        Assert.Equal(1, (await FiltersAsAdminAsync(scene.Church)).UpForReviewCount);
    }

    [Fact]
    public async Task Another_churchs_Persons_and_Teams_are_never_counted_and_nobody_signed_in_is_refused()
    {
        var scene = await SceneAsync();
        var other = await NewChurchAsync("Other Church");
        await other.AddPersonAsync("Oz", "Elsewhere");

        var filters = await FiltersAsAdminAsync(other);

        Assert.Equal(1, filters.UncoveredCount + CountOf(filters.MembershipStatuses, "Member"));
        Assert.DoesNotContain(filters.Teams, t => t.Label == "Visiting");
        await Assert.ThrowsAsync<NotPermittedException>(() => Open(scene.Church, null).GetRequiredService<IGetPeopleFiltersService>().GetAsync(false));
    }
}
