using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.MyVisits;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareSheet;

/// <summary>
/// That the Care sheet agrees with the Care list and My visits for the same Team at the same moment, follows the church's
/// Fine tuning as they do, and is open to every signed-in Role that may see Care lists and to no one else.
/// </summary>
public class CareSheetAgreementTests : CareSheetTest
{
    [Fact]
    public async Task A_Committee_sheets_entries_and_their_order_are_the_Care_lists_rows_for_the_same_Team()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, intervalDays: 30);
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, intervalDays: 365, coveredStatus: "Regular attender");
        var needy = await scene.Church.AddPersonAsync("Ivy", "Needy", status: "Inactive");
        await AddNeedAsync(scene.Church, needy, scene.Team, "Home from hospital");
        foreach (var (first, days, status) in new[] { ("Ema", -44, "Member"), ("Fin", -379, "Regular attender"), ("Gil", -27, "Member"), ("Hal", -23, "Member"), ("Jan", -2, "Member") })
        {
            var person = await scene.Church.AddPersonAsync(first, "Sample", status: status);
            await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(days), person);
        }

        var careList = await Sheets(scene.Church, scene.Church.AdminLoginId).GetRequiredService<IGetCareListService>().GetAsync(scene.Team);
        var sheet = (await GetAsAdminAsync(scene.Church, scene.Team)).Sheets.Single();

        Assert.Equal(careList.Rows.Select(r => r.Key).ToArray(), sheet.Groups.SelectMany(g => g.Entries).Select(e => e.Key).ToArray());
        Assert.Equal((careList.NeedCount, careList.OverdueCount, careList.DueSoonCount), (sheet.Counts.Needs, sheet.Counts.Overdue, sheet.Counts.DueSoon));
    }

    [Fact]
    public async Task A_Standing_Caregivers_sheet_holds_the_rows_of_their_My_visits_list_that_are_Overdue_or_Due_soon()
    {
        var scene = await StandingSceneAsync();
        await AddRuleAsync(scene.Church, "Yearly Elder visit", scene.Team, Unit.Household, 365);
        foreach (var (name, days) in new[] { ("Alpha", -400), ("Beta", -345), ("Gamma", -10), ("Delta", -380) })
        {
            var (household, members) = await AddHouseholdAsync(scene.Church, name, "Pat");
            await scene.Church.AddConnectionAsync(scene.Ada, scene.Team, Today.AddDays(days), members);
            await AddStandingAsync(scene.Church, scene.Team, scene.Ada, household);
        }

        var visits = await Sheets(scene.Church, scene.Church.AdminLoginId).GetRequiredService<IGetMyVisitsService>().GetAsync(scene.Team, scene.Ada);
        var sheet = (await GetAsAdminAsync(scene.Church, scene.Team)).Sheets.Single(s => s.Title == "Ada Wrenfield");

        Assert.Equal(
            visits.Main!.Rows.Where(r => r.State != CareState.Current).Select(r => r.Key).ToArray(),
            sheet.Groups.SelectMany(g => g.Entries).Select(e => e.Key).ToArray());
    }

    [Fact]
    public async Task Changing_when_Due_soon_begins_moves_an_entry_between_Current_and_Due_soon_as_it_does_on_the_Care_list()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, intervalDays: 30);
        var person = await scene.Church.AddPersonAsync("Gil", "Midway");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-15), person);   // due in 15 days; the window is 8

        var before = (await GetAsAdminAsync(scene.Church, scene.Team)).Sheets.Single();
        await SetFineTuningAsync(scene.Church, FineTuningValues.Defaults with { DueSoonSharePercent = 50, DueSoonFewestDays = 2, DueSoonMostDays = 30 });
        var after = (await GetAsAdminAsync(scene.Church, scene.Team)).Sheets.Single();
        var careList = await Sheets(scene.Church, scene.Church.AdminLoginId).GetRequiredService<IGetCareListService>().GetAsync(scene.Team);

        Assert.Empty(before.Groups);
        Assert.Equal(1, before.Counts.Current);
        Assert.Single(KeysOf(after, PrintedGroupKind.DueSoon));
        Assert.Equal(0, after.Counts.Current);
        Assert.Equal(careList.DueSoonCount, after.Counts.DueSoon);
    }

    [Fact]
    public async Task Every_signed_in_Role_that_may_see_Care_lists_may_read_the_sheets_of_a_Team_it_is_not_on()
    {
        var scene = await CommitteeSceneAsync();

        var viewer = await GetAsync(scene.Church, scene.ViewerLogin, scene.Team);
        var otherTeamsCoordinator = await GetAsync(scene.Church, scene.OtherCoordinatorLogin, scene.Team);

        Assert.Equal("Test Committee", viewer.TeamName);
        Assert.Equal("Test Committee", otherTeamsCoordinator.TeamName);
    }

    [Fact]
    public async Task A_Role_without_the_See_Care_lists_permission_is_refused()
    {
        var scene = await CommitteeSceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Timelines only", Permission.SeeTimelines);
        var login = await AddLoginAsync(scene.Church, "timelines@example.org", roleId: role);

        await Assert.ThrowsAsync<NotPermittedException>(() => GetAsync(scene.Church, login, scene.Team));
    }

    [Fact]
    public async Task Another_churchs_Team_is_not_found()
    {
        var scene = await CommitteeSceneAsync();
        var elsewhere = await NewChurchAsync("Elsewhere Church");
        var theirTeam = await elsewhere.AddTeamAsync("Their Committee", TeamType.Committee);

        await Assert.ThrowsAsync<ArgumentException>(() => GetAsAdminAsync(scene.Church, theirTeam));
        await Assert.ThrowsAsync<ArgumentException>(() => GetAsAdminAsync(scene.Church, 999999));
    }

    [Fact]
    public async Task The_Timeline_length_is_read_through_the_Settings_Service_so_a_signed_in_Login_without_a_Care_list_Role_cannot_get_it_by_another_route()
    {
        var scene = await CommitteeSceneAsync();

        var length = await Sheets(scene.Church, scene.ViewerLogin).GetRequiredService<IGetTimelineLengthService>().GetAsync();
        var sheets = await GetAsync(scene.Church, scene.ViewerLogin, scene.Team);

        Assert.Equal(length, sheets.TimelineMonths);
    }
}
