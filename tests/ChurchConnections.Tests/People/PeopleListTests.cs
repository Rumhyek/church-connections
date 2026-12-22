using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.People;

/// <summary>The People list: which Households, which members, which counts, for a search and for no filter at all.</summary>
public class PeopleListTests : PeopleTest
{
    private sealed record Scene(TestChurch Church, int Ada, int Bram, int Cleo, int Dana, int Eli);

    /// <summary>Quill (Ada, Bram, Cleo), Marsh (Dana) and Fenwick (Eli), all Members.</summary>
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var quill = await church.AddHouseholdAsync("Quill");
        var ada = await church.AddPersonAsync("Ada", "Quill", quill);
        var bram = await church.AddPersonAsync("Bram", "Quill", quill);
        var cleo = await church.AddPersonAsync("Cleo", "Quill", quill, "Child");
        var dana = await church.AddPersonAsync("Dana", "Marsh");
        var eli = await church.AddPersonAsync("Eli", "Fenwick");
        return new Scene(church, ada, bram, cleo, dana, eli);
    }

    [Fact]
    public async Task With_nothing_on_every_Household_is_listed_by_name_with_all_its_members_and_the_full_counts()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church);

        Assert.Equal(["Fenwick", "Marsh", "Quill"], HouseholdNames(list));
        Assert.Equal(3, list.HouseholdCount);
        Assert.Equal(5, list.PersonCount);
        var quill = list.Households.Single(h => h.Name == "Quill");
        Assert.Equal(["Ada Quill", "Bram Quill", "Cleo Quill"], quill.Members.Select(m => m.Name).ToArray());
        Assert.Equal("1 Invented Lane", quill.Address);
        Assert.All(list.Households.SelectMany(h => h.Members), m => Assert.True(m.Matches));
    }

    [Fact]
    public async Task A_member_carries_their_Membership_status_so_the_page_can_leave_out_Member()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church);

        var quill = list.Households.Single(h => h.Name == "Quill");
        Assert.Equal(["Member", "Member", "Child"], quill.Members.Select(m => m.MembershipStatus).ToArray());
    }

    [Fact]
    public async Task A_search_matches_any_part_of_a_name_in_any_case_and_keeps_the_whole_Household_with_only_the_match_marked()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "  bRA "));

        Assert.Equal(["Quill"], HouseholdNames(list));
        Assert.Equal(1, list.HouseholdCount);
        Assert.Equal(1, list.PersonCount);
        var quill = list.Households.Single();
        Assert.Equal(3, quill.Members.Count);
        Assert.Equal(["Bram Quill"], MatchingNames(list));
        Assert.Equal(1, quill.MatchCount);
    }

    [Fact]
    public async Task A_search_on_a_surname_matches_each_member_and_the_Person_count_counts_Persons_not_members()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "quill"));

        Assert.Equal(1, list.HouseholdCount);
        Assert.Equal(3, list.PersonCount);
        Assert.Equal(["Ada Quill", "Bram Quill", "Cleo Quill"], MatchingNames(list));
    }

    [Fact]
    public async Task Every_word_of_a_search_must_be_in_the_first_or_last_name_in_either_order_as_in_the_Log_form_search()
    {
        var scene = await SceneAsync();
        var find = Open(scene.Church, scene.Church.AdminLoginId).GetRequiredService<Abstractions.LogConnection.IFindVisiteeService>();

        foreach (var text in new[] { "quill ada", "ada quill", "A QU", "a_" })
        {
            var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: text));
            var found = await find.FindAsync(text);

            Assert.Equal(found.Select(v => v.PersonId).Order().ToArray(), list.Households.SelectMany(h => h.Members).Where(m => m.Matches).Select(m => m.PersonId).Order().ToArray());
        }

        var both = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "quill ada"));
        Assert.Equal(["Ada Quill"], MatchingNames(both));
        Assert.Empty((await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "a_"))).Households);
    }

    [Fact]
    public async Task A_search_that_matches_no_one_gives_zero_counts_and_an_empty_list()
    {
        var scene = await SceneAsync();

        var list = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "zzz"));

        Assert.Equal(0, list.HouseholdCount);
        Assert.Equal(0, list.PersonCount);
        Assert.Empty(list.Households);
    }

    [Fact]
    public async Task Asking_for_15_and_then_30_Households_returns_the_same_first_15_and_the_same_counts()
    {
        var church = await NewChurchAsync();
        for (var i = 1; i <= 20; i++)
        {
            await church.AddPersonAsync($"Pat{i}", $"Fam{i:D2}");
        }

        var first = await ListAsAdminAsync(church, new PeopleListQuery(HouseholdsToReturn: 15));
        var second = await ListAsAdminAsync(church, new PeopleListQuery(HouseholdsToReturn: 30));

        Assert.Equal(15, first.Households.Count);
        Assert.Equal(20, second.Households.Count);
        Assert.Equal(HouseholdNames(first), HouseholdNames(second).Take(15).ToArray());
        Assert.Equal(20, first.HouseholdCount);
        Assert.Equal(first.HouseholdCount, second.HouseholdCount);
        Assert.Equal(first.PersonCount, second.PersonCount);
    }

    [Fact]
    public async Task Persons_with_an_inactive_Membership_status_are_not_listed_counted_or_matched_until_Include_inactive_is_on()
    {
        var scene = await SceneAsync();
        var gone = await scene.Church.AddPersonAsync("Fay", "Quill", await HouseholdOfAsync(scene.Church, scene.Ada), "Moved away");
        var lone = await scene.Church.AddPersonAsync("Gus", "Lonesome", status: "Deceased");

        var off = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "quill"));
        var offLonesome = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "lonesome"));
        var all = await ListAsAdminAsync(scene.Church);
        var on = await ListAsAdminAsync(scene.Church, new PeopleListQuery(IncludeInactive: true));
        var onSearch = await ListAsAdminAsync(scene.Church, new PeopleListQuery(SearchText: "lonesome", IncludeInactive: true));

        Assert.DoesNotContain(off.Households.SelectMany(h => h.Members), m => m.PersonId == gone);
        Assert.Equal(3, off.PersonCount);
        Assert.Empty(offLonesome.Households);
        Assert.Equal(["Fenwick", "Marsh", "Quill"], HouseholdNames(all));
        Assert.Equal(5, all.PersonCount);
        Assert.Equal(["Fenwick", "Lonesome", "Marsh", "Quill"], HouseholdNames(on));
        Assert.Equal(7, on.PersonCount);
        Assert.Contains(on.Households.SelectMany(h => h.Members), m => m.PersonId == gone && m.MembershipStatus == "Moved away");
        Assert.Equal(["Gus Lonesome"], MatchingNames(onSearch));
        Assert.Equal(lone, onSearch.Households.Single().Members.Single().PersonId);
    }

    [Fact]
    public async Task Include_inactive_alone_is_a_wider_list_and_not_a_filter_so_every_member_still_matches()
    {
        var scene = await SceneAsync();
        await scene.Church.AddPersonAsync("Gus", "Lonesome", status: "Deceased");

        var on = await ListAsAdminAsync(scene.Church, new PeopleListQuery(IncludeInactive: true));

        Assert.Equal(6, on.PersonCount);
        Assert.All(on.Households.SelectMany(h => h.Members), m => Assert.True(m.Matches));
        Assert.False(new PeopleListQuery(IncludeInactive: true).IsNarrowed);
    }

    [Fact]
    public async Task Another_church_is_never_listed_or_counted()
    {
        var scene = await SceneAsync();
        var other = await NewChurchAsync("Other Church");
        await other.AddPersonAsync("Oz", "Elsewhere");

        var list = await ListAsAdminAsync(scene.Church);
        var otherList = await ListAsAdminAsync(other);

        Assert.DoesNotContain("Elsewhere", HouseholdNames(list));
        Assert.Equal(5, list.PersonCount);
        Assert.Equal(["Elsewhere"], HouseholdNames(otherList));
        Assert.Equal(1, otherList.PersonCount);
    }

    [Fact]
    public async Task A_deleted_Person_or_Household_does_not_appear()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            (await context.Persons.SingleAsync(p => p.Id == scene.Bram)).IsDeleted = true;
            (await context.Households.SingleAsync(h => h.Name == "Marsh")).IsDeleted = true;
            (await context.Persons.SingleAsync(p => p.Id == scene.Dana)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var list = await ListAsAdminAsync(scene.Church);

        Assert.Equal(["Fenwick", "Quill"], HouseholdNames(list));
        Assert.Equal(["Ada Quill", "Cleo Quill"], list.Households.Single(h => h.Name == "Quill").Members.Select(m => m.Name).ToArray());
        Assert.Equal(3, list.PersonCount);
    }

    [Fact]
    public async Task Nobody_signed_in_is_refused()
    {
        var scene = await SceneAsync();

        var service = Open(scene.Church, null).GetRequiredService<IGetPeopleListService>();

        await Assert.ThrowsAsync<NotPermittedException>(() => service.GetAsync(new PeopleListQuery()));
    }

    [Fact]
    public async Task Every_Role_may_search_and_browse_a_custom_Role_with_no_permissions_included()
    {
        var scene = await SceneAsync();
        var viewer = await AddViewerAsync(scene.Church);
        var bare = await AddLoginAsync(scene.Church, "bare@example.org", roleId: await AddCustomRoleAsync(scene.Church, "Bare"));

        Assert.Equal(5, (await ListAsync(scene.Church, viewer)).PersonCount);
        Assert.Equal(5, (await ListAsync(scene.Church, bare)).PersonCount);
    }

    private static async Task<int> HouseholdOfAsync(TestChurch church, int personId)
    {
        await using var context = church.Context();
        return await context.Persons.Where(p => p.Id == personId).Select(p => p.HouseholdId).SingleAsync();
    }
}
