using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.CareSheet;

/// <summary>What an entry on the Care sheet shows: its Last visit, its Timeline, and which Needs are on the Team's sheet.</summary>
public class CareSheetEntryTests : CareSheetTest
{
    private static PrintedEntry EntryNamed(PrintedCareSheets sheets, string name) =>
        sheets.Sheets.SelectMany(s => s.Groups).SelectMany(g => g.Entries).Single(e => e.Name == name);

    [Fact]
    public async Task Last_visit_is_the_last_Connection_that_counted_toward_the_Rule_and_a_card_an_attempt_or_a_decline_is_not_it()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var visitee = await scene.Church.AddPersonAsync("Lee", "Fenwick");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-60), visitee);
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-40), Outcome.Completed, [visitee], kind: "Card");
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-20), Outcome.Attempted, [visitee]);
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-10), Outcome.Declined, [visitee]);

        var entry = EntryNamed(await GetAsAdminAsync(scene.Church, scene.Team), "Lee Fenwick");

        Assert.Equal(new PrintedLastVisit("B. Yarrowby", Today.AddDays(-60)), entry.LastVisit);
    }

    [Fact]
    public async Task An_entry_nobody_has_visited_has_no_Last_visit_and_is_not_Overdue_on_the_day_the_Rule_began_covering_it()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, tookEffectOn: Today.AddDays(-45));
        await scene.Church.AddPersonAsync("Rae", "Newlycovered");
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, intervalDays: 365, tookEffectOn: Today, coveredStatus: "Regular attender");
        await scene.Church.AddPersonAsync("Sol", "Brandnew", status: "Regular attender");

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        var overdue = EntryNamed(sheets, "Rae Newlycovered");
        Assert.Null(overdue.LastVisit);
        Assert.Equal("2 weeks late", overdue.LatenessText);
        Assert.DoesNotContain(sheets.Sheets.Single().Groups.SelectMany(g => g.Entries), e => e.Name == "Sol Brandnew");
        Assert.Equal(1, sheets.Sheets.Single().Counts.Current);
    }

    [Fact]
    public async Task A_Needs_Last_visit_is_the_most_recent_completed_Connection_of_any_Kind()
    {
        var scene = await CommitteeSceneAsync();
        var visitee = await scene.Church.AddPersonAsync("Moe", "Needsome", status: "Inactive");
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-90), Outcome.Completed, [visitee]);
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-30), Outcome.Completed, [visitee], kind: "Card");
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-5), Outcome.Attempted, [visitee]);
        await AddNeedAsync(scene.Church, visitee, scene.Team, "Needs a lift");

        var entry = EntryNamed(await GetAsAdminAsync(scene.Church, scene.Team), "Moe Needsome");

        Assert.Equal(new PrintedLastVisit("C. Zellmoor", Today.AddDays(-30)), entry.LastVisit);
    }

    [Fact]
    public async Task The_Timeline_holds_every_Connection_with_the_Person_from_any_Team_and_every_Outcome_oldest_first_and_stops_at_the_Timeline_length()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var visitee = await scene.Church.AddPersonAsync("Lee", "Fenwick");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-500), visitee);                                           // older than 12 months
        await AddConnectionAsync(scene.Church, scene.Ben, scene.OtherTeam, Today.AddDays(-100), Outcome.Completed, [visitee], kind: "Call");  // another Team
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-60), Outcome.Declined, [visitee]);
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-30), Outcome.Attempted, [visitee], kind: "Card");
        var other = await scene.Church.AddPersonAsync("Not", "Included");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-10), other);

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        Assert.Equal(12, sheets.TimelineMonths);
        Assert.Equal(
            [(Today.AddDays(-100), "Call", Outcome.Completed), (Today.AddDays(-60), "Visit", Outcome.Declined), (Today.AddDays(-30), "Card", Outcome.Attempted)],
            EntryNamed(sheets, "Lee Fenwick").Timeline.Select(m => (m.Date, m.KindName, m.Outcome)).ToArray());
    }

    [Fact]
    public async Task A_longer_Timeline_length_from_Settings_reaches_further_back()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var visitee = await scene.Church.AddPersonAsync("Lee", "Fenwick");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-500), visitee);
        await using (var context = scene.Church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == scene.Church.Id)).TimelineMonths = 24;
            await context.SaveChangesAsync();
        }

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        Assert.Equal(24, sheets.TimelineMonths);
        Assert.Single(EntryNamed(sheets, "Lee Fenwick").Timeline);
    }

    [Fact]
    public async Task A_Households_Timeline_holds_the_Connections_of_all_its_members_and_the_legend_names_a_Kind_an_Admin_added()
    {
        var scene = await CommitteeSceneAsync();
        await AddRuleAsync(scene.Church, "Household visit", scene.Team, Unit.Household, 30);
        var (_, members) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo", "Kit");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-51), members[0]);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-45), Outcome.Attempted, [members[1]], kind: "Call");
        await AddKindAsync(scene.Church, "Home delivery", KindPicture.House);

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        Assert.Equal(2, EntryNamed(sheets, "Marlowe").Timeline.Count);
        Assert.Contains(sheets.Kinds, k => k.Name == "Home delivery" && k.Picture == KindPicture.House);
        Assert.Contains(sheets.Kinds, k => k.Name == "Visit");
    }

    [Fact]
    public async Task Needs_are_this_Teams_open_Needs_only_and_a_Need_stays_until_a_completed_Connection_is_logged_from_it_or_it_is_closed_by_hand()
    {
        var scene = await CommitteeSceneAsync();
        var person = await scene.Church.AddPersonAsync("Quin", "Needful", status: "Inactive");
        var mine = await AddNeedAsync(scene.Church, person, scene.Team, "Belongs here");
        await AddNeedAsync(scene.Church, person, scene.OtherTeam, "Belongs elsewhere");
        var closedByHand = await AddNeedAsync(scene.Church, person, scene.Team, "Closed by hand");
        var closedByVisit = await AddNeedAsync(scene.Church, person, scene.Team, "Closed by a visit");
        var attempted = await AddNeedAsync(scene.Church, person, scene.Team, "Tried but not done");
        await CloseNeedAsync(scene.Church, closedByHand);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-1), Outcome.Completed, [person], needId: closedByVisit);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-1), Outcome.Attempted, [person], needId: attempted);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-2), Outcome.Completed, [person]);   // some other Connection with the same Person

        var sheet = (await GetAsAdminAsync(scene.Church, scene.Team)).Sheets.Single();

        Assert.Equal([$"need:{mine}", $"need:{attempted}"], KeysOf(sheet, PrintedGroupKind.Needs));
        Assert.Equal(2, sheet.Counts.Needs);
    }
}
