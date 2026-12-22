using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Timelines;

/// <summary>Which Persons are on the rows of the Timelines table for each kind of set.</summary>
public class GetTimelinesSetTests : TimelinesTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Rue, int Pia, int Pat, int Dana);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var pellworth = await church.AddHouseholdAsync("Pellworth");
        var pia = await church.AddPersonAsync("Pia", "Pellworth", pellworth);
        var pat = await church.AddPersonAsync("Pat", "Pellworth", pellworth);
        var dana = await church.AddPersonAsync("Dana", "Elmsley", status: "Moved away");
        await AddCircumstanceAsync(church, olga, "Home bound", start: Today.AddDays(-60));
        return new Scene(church, olga, rue, pia, pat, dana);
    }

    private static IEnumerable<int> Ids(TimelineTable table) => table.Rows.Select(r => r.PersonId);

    [Fact]
    public async Task A_Teams_set_holds_the_Persons_its_Rules_cover_and_the_members_of_Households_its_Household_Rules_cover_each_once()
    {
        var scene = await SceneAsync();
        var admin = AsAdmin(scene.Church);
        var elders = await scene.Church.TeamIdAsync("Elders");
        var committee = await scene.Church.TeamIdAsync("We Care Committee");

        var committeeTable = await TableAsync(admin, TimelineSet.OfTeam(committee));
        var eldersTable = await TableAsync(admin, TimelineSet.OfTeam(elders));

        Assert.Equal([scene.Olga], Ids(committeeTable));
        Assert.Equal("We Care Committee's Persons", committeeTable.SetLabel);
        // The yearly Elder visit covers each Household with a Member: Pat and Pia share one, and Dana has moved away.
        Assert.Equal(new[] { scene.Olga, scene.Rue, scene.Pat, scene.Pia }.Order(), Ids(eldersTable).Order());
        Assert.Equal(eldersTable.Rows.Count, Ids(eldersTable).Distinct().Count());
    }

    [Fact]
    public async Task A_Caregivers_Standing_assignments_set_holds_the_members_of_the_Households_held_and_a_single_Person_held_as_an_exception()
    {
        var scene = await SceneAsync();
        var elder = await scene.Church.AddPersonAsync("Eli", "Fairweather");
        await AddCaregiverAsync(scene.Church, "Elders", elder);
        await using (var context = scene.Church.Context())
        {
            var household = (await context.Persons.FindAsync(scene.Pia))!.HouseholdId;
            await AddStandingAsync(scene.Church, "Elders", elder, householdId: household);
        }

        await AddStandingAsync(scene.Church, "Elders", elder, personId: scene.Rue);

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.OfCaregiverStanding(elder));

        Assert.Equal(new[] { scene.Rue, scene.Pat, scene.Pia }.Order(), Ids(table).Order());
        Assert.Equal("Eli Fairweather's Standing assignments", table.SetLabel);
    }

    [Fact]
    public async Task A_Household_set_holds_its_members_and_names_the_Household()
    {
        var scene = await SceneAsync();
        int household;
        await using (var context = scene.Church.Context())
        {
            household = (await context.Persons.FindAsync(scene.Pia))!.HouseholdId;
        }

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.OfHousehold(household));

        Assert.Equal(new[] { scene.Pat, scene.Pia }.Order(), Ids(table).Order());
        Assert.Equal("The Pellworth household", table.SetLabel);
        Assert.All(table.Rows, r => Assert.Equal("Pellworth", r.HouseholdName));
    }

    [Fact]
    public async Task A_Circumstance_set_holds_the_Persons_who_currently_have_it_and_not_those_for_whom_it_has_ended()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Rue, "Home bound", start: Today.AddDays(-200), end: Today.AddDays(-20));
        var type = await scene.Church.CircumstanceTypeIdAsync("Home bound");

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.OfCircumstanceType(type));

        Assert.Equal([scene.Olga], Ids(table));
        Assert.Equal("Home bound", table.SetLabel);
    }

    [Fact]
    public async Task Everyone_holds_the_Persons_with_an_active_Membership_status_and_not_those_without()
    {
        var scene = await SceneAsync();

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone);

        Assert.Equal(new[] { scene.Olga, scene.Rue, scene.Pat, scene.Pia }.Order(), Ids(table).Order());
        Assert.DoesNotContain(scene.Dana, Ids(table));
    }

    [Fact]
    public async Task Rows_are_in_last_name_then_first_name_order_with_nothing_else_applied()
    {
        var scene = await SceneAsync();

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone);

        Assert.Equal(["Olga Ashdown", "Rue Dunmere", "Pat Pellworth", "Pia Pellworth"], table.Rows.Select(r => r.FullName));
    }

    [Fact]
    public async Task A_set_that_does_not_exist_is_not_found_and_so_is_one_in_another_church()
    {
        var scene = await SceneAsync();
        var other = await NewChurchAsync("Another Invented Church");
        await other.AddPersonAsync("Zed", "Zimmer");
        var otherTeam = await other.TeamIdAsync("Elders");

        var admin = AsAdmin(scene.Church);
        var service = admin.GetRequiredService<IGetTimelinesService>();
        var everyone = await TableAsync(admin, TimelineSet.Everyone);

        Assert.Null(await service.GetAsync(TimelineSet.OfTeam(otherTeam), 12));
        Assert.Null(await service.GetAsync(TimelineSet.OfHousehold(999_999), 12));
        Assert.DoesNotContain("Zed Zimmer", everyone.Rows.Select(r => r.FullName));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(13)]
    public async Task A_span_other_than_6_12_18_or_24_months_is_refused(int span)
    {
        var scene = await SceneAsync();
        var service = AsAdmin(scene.Church).GetRequiredService<IGetTimelinesService>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetAsync(TimelineSet.Everyone, span));
    }

    [Fact]
    public async Task A_Login_whose_Role_does_not_hold_See_Timelines_is_refused()
    {
        var scene = await SceneAsync();
        int loginId;
        await using (var context = scene.Church.Context())
        {
            var role = new ChurchConnections.Domain.Settings.Role { Name = "Care lists only" };
            role.Permissions.Add(new ChurchConnections.Domain.Settings.RolePermission { Permission = Permission.SeeCareLists });
            context.Roles.Add(role);
            await context.SaveChangesAsync();
        }

        loginId = await AddLoginAsync(scene.Church, "carelists@example.org", "Care lists only");
        var scope = As(scene.Church, loginId);

        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetTimelinesService>().GetAsync(TimelineSet.Everyone, 12));
        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetTimelineSetsService>().GetAsync());
    }
}
