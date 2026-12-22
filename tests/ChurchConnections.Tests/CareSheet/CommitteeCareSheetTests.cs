using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareSheet;

/// <summary>What the Care sheet returns for a Committee Team: one sheet with a Going column, grouped by what is needed.</summary>
public class CommitteeCareSheetTests : CareSheetTest
{
    [Fact]
    public async Task A_Committee_Team_gets_one_sheet_with_a_Going_column_and_the_groups_Needs_Overdue_Due_soon_with_Current_counted_not_listed()
    {
        var scene = await CommitteeSceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var late = await scene.Church.AddPersonAsync("Ema", "Shortlate");
        var dueSoon = await scene.Church.AddPersonAsync("Gil", "Duesoon");
        var current = await scene.Church.AddPersonAsync("Hope", "Current");
        var needy = await scene.Church.AddPersonAsync("Ivy", "Needy", status: "Inactive");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-44), late);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-25), dueSoon);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-2), current);
        var need = await AddNeedAsync(scene.Church, needy, scene.Team, "Home from hospital");

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        var sheet = Assert.Single(sheets.Sheets);
        Assert.Equal("Test Committee", sheet.Title);
        Assert.Null(sheet.Subtitle);
        Assert.True(sheet.HasGoingColumn);
        Assert.Equal(new PrintedCounts(1, 1, 1, 1), sheet.Counts);
        Assert.Equal([PrintedGroupKind.Needs, PrintedGroupKind.Overdue, PrintedGroupKind.DueSoon], sheet.Groups.Select(g => g.Kind).ToArray());
        Assert.Equal([$"need:{need}"], KeysOf(sheet, PrintedGroupKind.Needs));
        Assert.Equal([$"rule:{rule}:person:{late}"], KeysOf(sheet, PrintedGroupKind.Overdue));
        Assert.Equal([$"rule:{rule}:person:{dueSoon}"], KeysOf(sheet, PrintedGroupKind.DueSoon));
        Assert.DoesNotContain(sheet.Groups.SelectMany(g => g.Entries), e => e.Key.EndsWith($":person:{current}"));
        Assert.Null(sheets.Summary);
        Assert.Equal((scene.Team, "Test Committee", TeamType.Committee), (sheets.TeamId, sheets.TeamName, sheets.TeamType));
        Assert.Equal(Today, sheets.PrintedOn);
        Assert.Equal("December 2026", sheets.Period);
    }

    [Fact]
    public async Task Empty_groups_are_left_off_and_a_Team_with_nothing_waiting_returns_a_sheet_with_zero_counts_and_no_groups()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var current = await scene.Church.AddPersonAsync("Hope", "Current");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-2), current);

        var sheet = Assert.Single((await GetAsAdminAsync(scene.Church, scene.Team)).Sheets);

        Assert.Equal(new PrintedCounts(0, 0, 0, 1), sheet.Counts);
        Assert.Empty(sheet.Groups);
    }

    [Fact]
    public async Task Entries_are_ordered_Needs_oldest_first_Overdue_by_Lateness_and_Due_soon_soonest_first()
    {
        var scene = await CommitteeSceneAsync();
        var monthly = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, intervalDays: 30);
        var yearly = await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, intervalDays: 365, coveredStatus: "Regular attender");
        var monthlyLate = await scene.Church.AddPersonAsync("Ema", "Monthlylate");
        var yearlyLate = await scene.Church.AddPersonAsync("Fin", "Yearlylate", status: "Regular attender");
        var soonest = await scene.Church.AddPersonAsync("Gil", "Soonest");
        var later = await scene.Church.AddPersonAsync("Hal", "Later");
        var older = await scene.Church.AddPersonAsync("Ivy", "Older", status: "Inactive");
        var newer = await scene.Church.AddPersonAsync("Jon", "Newer", status: "Inactive");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-44), monthlyLate);   // 14 days late on 30
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-379), yearlyLate);   // 14 days late on 365
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-27), soonest);       // due in 3 days
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-23), later);         // due in 7 days
        var newerNeed = await AddNeedAsync(scene.Church, newer, scene.Team, "Newer need", daysAgo: 2);
        var olderNeed = await AddNeedAsync(scene.Church, older, scene.Team, "Older need", daysAgo: 9);

        var sheet = Assert.Single((await GetAsAdminAsync(scene.Church, scene.Team)).Sheets);

        Assert.Equal([$"need:{olderNeed}", $"need:{newerNeed}"], KeysOf(sheet, PrintedGroupKind.Needs));
        Assert.Equal([$"rule:{monthly}:person:{monthlyLate}", $"rule:{yearly}:person:{yearlyLate}"], KeysOf(sheet, PrintedGroupKind.Overdue));
        Assert.Equal([$"rule:{monthly}:person:{soonest}", $"rule:{monthly}:person:{later}"], KeysOf(sheet, PrintedGroupKind.DueSoon));
    }

    [Fact]
    public async Task An_entry_names_who_it_is_for_whether_a_Household_why_how_late_and_is_late_only_when_a_Need_or_Overdue()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Household visit", scene.Team, Unit.Household, 30);
        var (household, members) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo", "Kit");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-51), members);   // 21 days late
        var dueSoon = await scene.Church.AddPersonAsync("Gil", "Duesoon", status: "Regular attender");
        await AddRuleAsync(scene.Church, "Person visit", scene.Team, Unit.Person, 30, coveredStatus: "Regular attender");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-25), dueSoon);
        var needy = await scene.Church.AddPersonAsync("Ivy", "Needy", status: "Inactive");
        await AddNeedAsync(scene.Church, needy, scene.Team, "Home from hospital", daysAgo: 5);

        var sheet = Assert.Single((await GetAsAdminAsync(scene.Church, scene.Team)).Sheets);

        var overdue = sheet.Groups.Single(g => g.Kind == PrintedGroupKind.Overdue).Entries.Single(e => e.IsHousehold);
        Assert.Equal("Marlowe", overdue.Name);
        Assert.Equal("Household visit", overdue.Why);
        Assert.Equal("3 weeks late", overdue.LatenessText);
        Assert.True(overdue.IsLate);
        var need = sheet.Groups.Single(g => g.Kind == PrintedGroupKind.Needs).Entries.Single();
        Assert.Equal(("Ivy Needy", false, "Home from hospital", "Raised 5 days ago", true), (need.Name, need.IsHousehold, need.Why, need.LatenessText, need.IsLate));
        var soon = sheet.Groups.Single(g => g.Kind == PrintedGroupKind.DueSoon).Entries.Single(e => e.Name == "Gil Duesoon");
        Assert.Equal(("Due in 5 days", false), (soon.LatenessText, soon.IsLate));
        Assert.Equal(household, int.Parse(overdue.Key.Split(':')[3]));
    }

    [Fact]
    public async Task Going_carries_the_assigned_Caregiver_and_no_Suggestion_and_an_unassigned_entry_carries_the_Suggestion()
    {
        var scene = await CommitteeSceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var assigned = await scene.Church.AddPersonAsync("Ema", "Assigned");
        var open = await scene.Church.AddPersonAsync("Fin", "Open");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-44), assigned);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-44), open);
        await Sheets(scene.Church, scene.CoordinatorLogin).GetRequiredService<IMakeAssignmentService>()
            .MakeAsync(scene.Team, new CareRowTarget(rule, assigned, null, null), scene.Cara);

        var sheet = Assert.Single((await GetAsAdminAsync(scene.Church, scene.Team)).Sheets);

        var entries = sheet.Groups.Single().Entries;
        var assignedEntry = entries.Single(e => e.Name == "Ema Assigned");
        Assert.Equal(("C. Zellmoor", null), (assignedEntry.GoingName, assignedEntry.SuggestedName));
        var openEntry = entries.Single(e => e.Name == "Fin Open");
        Assert.Null(openEntry.GoingName);
        Assert.NotNull(openEntry.SuggestedName);
        Assert.Contains(openEntry.SuggestedName, new[] { "A. Wrenfield", "B. Yarrowby", "C. Zellmoor" });
    }
}
