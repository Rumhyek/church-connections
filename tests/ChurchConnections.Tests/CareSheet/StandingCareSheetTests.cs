using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareSheet;

/// <summary>What the Care sheets of a Standing Team are: a sheet for each Caregiver in Team order, then a summary.</summary>
public class StandingCareSheetTests : CareSheetTest
{
    /// <summary>Gives each of Ada, Ben and Cara some Households under a yearly Elder visit, in a known state.</summary>
    private async Task<(StandingScene Scene, int Rule)> ElderVisitsAsync()
    {
        var scene = await StandingSceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Yearly Elder visit", scene.Team, Unit.Household, 365);

        // Ada: one Overdue, one Due soon, one Current.
        var (adaLate, adaLateMembers) = await AddHouseholdAsync(scene.Church, "Adalate", "Al");
        var (adaSoon, adaSoonMembers) = await AddHouseholdAsync(scene.Church, "Adasoon", "Bo");
        var (adaFine, adaFineMembers) = await AddHouseholdAsync(scene.Church, "Adafine", "Cy");
        await scene.Church.AddConnectionAsync(scene.Ada, scene.Team, Today.AddDays(-400), adaLateMembers);
        await scene.Church.AddConnectionAsync(scene.Ada, scene.Team, Today.AddDays(-340), adaSoonMembers);
        await scene.Church.AddConnectionAsync(scene.Ada, scene.Team, Today.AddDays(-10), adaFineMembers);
        foreach (var household in new[] { adaLate, adaSoon, adaFine })
        {
            await AddStandingAsync(scene.Church, scene.Team, scene.Ada, household);
        }

        // Ben: nothing due, one Current.
        var (benFine, benFineMembers) = await AddHouseholdAsync(scene.Church, "Benfine", "Di");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-20), benFineMembers);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, benFine);

        // Cara: one Overdue.
        var (caraLate, caraLateMembers) = await AddHouseholdAsync(scene.Church, "Caralate", "Ed");
        await scene.Church.AddConnectionAsync(scene.Cara, scene.Team, Today.AddDays(-380), caraLateMembers);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, caraLate);

        // No Caregiver yet: one Overdue Household.
        var (_, orphanMembers) = await AddHouseholdAsync(scene.Church, "Orphaned", "Flo");
        await scene.Church.AddConnectionAsync(scene.Ada, scene.Team, Today.AddDays(-390), orphanMembers);
        return (scene, rule);
    }

    [Fact]
    public async Task A_Standing_Team_returns_a_sheet_for_each_Caregiver_in_Team_order_with_only_their_own_Overdue_and_Due_soon_Households_and_no_Going_column()
    {
        var (scene, rule) = await ElderVisitsAsync();

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        Assert.Equal(["Ada Wrenfield", "Ben Yarrowby", "Cara Zellmoor"], sheets.Sheets.Select(s => s.Title).ToArray());
        Assert.All(sheets.Sheets, s => Assert.Equal(("Test Elders", false), (s.Subtitle, s.HasGoingColumn)));
        var ada = sheets.Sheets[0];
        Assert.Equal([PrintedGroupKind.Overdue, PrintedGroupKind.DueSoon], ada.Groups.Select(g => g.Kind).ToArray());
        Assert.Equal(["Adalate"], ada.Groups[0].Entries.Select(e => e.Name).ToArray());
        Assert.Equal(["Adasoon"], ada.Groups[1].Entries.Select(e => e.Name).ToArray());
        Assert.All(ada.Groups.SelectMany(g => g.Entries), e => Assert.Equal((null, null, true), (e.GoingName, e.SuggestedName, e.IsHousehold)));
        Assert.StartsWith($"rule:{rule}:household:", ada.Groups[0].Entries[0].Key);
        Assert.Equal(new PrintedCounts(null, 1, 1, 1), ada.Counts);
        Assert.Equal(["Caralate"], sheets.Sheets[2].Groups.Single().Entries.Select(e => e.Name).ToArray());
    }

    [Fact]
    public async Task A_Caregiver_with_nothing_due_still_gets_a_sheet_with_no_groups()
    {
        var (scene, _) = await ElderVisitsAsync();

        var ben = (await GetAsAdminAsync(scene.Church, scene.Team)).Sheets.Single(s => s.Title == "Ben Yarrowby");

        Assert.Empty(ben.Groups);
        Assert.Equal(new PrintedCounts(null, 0, 0, 1), ben.Counts);
    }

    [Fact]
    public async Task The_summary_lists_each_Caregiver_in_Team_order_whatever_their_counts_and_the_counts_add_up_to_the_Teams()
    {
        var (scene, _) = await ElderVisitsAsync();

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        var summary = sheets.Summary!;
        Assert.Equal(
            [("Ada Wrenfield", 3, 1, 1, 1), ("Ben Yarrowby", 1, 0, 0, 1), ("Cara Zellmoor", 1, 1, 0, 0), ("No Caregiver yet", 1, 1, 0, 0)],
            summary.Select(l => (l.Name, l.Households, l.Overdue, l.DueSoon, l.Current)).ToArray());
        Assert.Equal([false, false, false, true], summary.Select(l => l.IsNoCaregiver).ToArray());

        var whole = (await Sheets(scene.Church, scene.Church.AdminLoginId).GetRequiredService<Abstractions.MyVisits.IGetMyVisitsService>().GetAsync(scene.Team))!;
        var all = new[] { whole.Main }.Concat(whole.Others).Append(whole.NoCaregiver).Where(l => l is not null).Select(l => l!.Counts).ToList();
        Assert.Equal(all.Sum(c => c.Overdue), summary.Sum(l => l.Overdue));
        Assert.Equal(all.Sum(c => c.DueSoon), summary.Sum(l => l.DueSoon));
        Assert.Equal(all.Sum(c => c.Current), summary.Sum(l => l.Current));
    }

    [Fact]
    public async Task The_no_Caregiver_line_appears_only_when_a_Household_has_none()
    {
        var scene = await StandingSceneAsync();
        await AddRuleAsync(scene.Church, "Yearly Elder visit", scene.Team, Unit.Household, 365);
        var (household, members) = await AddHouseholdAsync(scene.Church, "Held", "Gus");
        await scene.Church.AddConnectionAsync(scene.Ada, scene.Team, Today.AddDays(-400), members);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, household);

        var summary = (await GetAsAdminAsync(scene.Church, scene.Team)).Summary!;

        Assert.Equal(["Ada Wrenfield", "Ben Yarrowby", "Cara Zellmoor"], summary.Select(l => l.Name).ToArray());
    }

    [Fact]
    public async Task A_Need_of_a_Standing_Team_prints_on_the_sheet_of_the_Caregiver_who_holds_that_Person_and_is_counted_there()
    {
        var scene = await StandingSceneAsync();
        var (household, members) = await AddHouseholdAsync(scene.Church, "Held", "Gus");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, household);
        var need = await AddNeedAsync(scene.Church, members[0], scene.Team, "Needs a ride");

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        var ben = sheets.Sheets.Single(s => s.Title == "Ben Yarrowby");
        Assert.Equal([$"need:{need}"], KeysOf(ben, PrintedGroupKind.Needs));
        Assert.Equal(1, ben.Counts.Needs);
        Assert.Null(sheets.Sheets.Single(s => s.Title == "Ada Wrenfield").Counts.Needs);
    }

    [Fact]
    public async Task A_Need_nobody_holds_prints_on_a_No_Caregiver_yet_sheet_after_the_Caregivers_and_not_in_the_Household_summary()
    {
        var scene = await StandingSceneAsync();
        var (_, members) = await AddHouseholdAsync(scene.Church, "Unheld", "Gus");
        var need = await AddNeedAsync(scene.Church, members[0], scene.Team, "Needs a ride");

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        Assert.Equal(["Ada Wrenfield", "Ben Yarrowby", "Cara Zellmoor", "No Caregiver yet"], sheets.Sheets.Select(s => s.Title).ToArray());
        var nobody = sheets.Sheets[^1];
        Assert.Equal([$"need:{need}"], KeysOf(nobody, PrintedGroupKind.Needs));
        Assert.Equal(1, nobody.Counts.Needs);
        Assert.DoesNotContain(sheets.Summary!, l => l.IsNoCaregiver);
    }

    [Fact]
    public async Task A_Standing_Team_with_one_Caregiver_prints_one_sheet_for_the_Team_and_no_summary()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Solo Elders", TeamType.Standing, ada);
        await AddRuleAsync(church, "Yearly Elder visit", team, Unit.Household, 365);
        var (_, members) = await AddHouseholdAsync(church, "Late", "Hal");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-400), members);

        var sheets = await GetAsAdminAsync(church, team);

        var sheet = Assert.Single(sheets.Sheets);
        Assert.Equal(("Solo Elders", null, false), (sheet.Title, sheet.Subtitle, sheet.HasGoingColumn));
        Assert.Equal(["Late"], sheet.Groups.Single().Entries.Select(e => e.Name).ToArray());
        Assert.Null(sheets.Summary);
    }
}
