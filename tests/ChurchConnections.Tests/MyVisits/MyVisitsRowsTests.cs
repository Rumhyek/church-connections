using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.MyVisits;
using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.MyVisits;

/// <summary>What a row says, how it follows a Connection logged through the logging Service, and what Needs do on a Standing Team.</summary>
public class MyVisitsRowsTests : MyVisitsTest
{
    private sealed record Quills(int Rule, int Household, int[] People);

    /// <summary>Ben holds the Quill household, which has a yearly Visit Rule and has not been visited for a year and a day.</summary>
    private async Task<(Scene Scene, Quills Quills)> OverdueQuillsAsync(int intervalDays = 365)
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, intervalDays);
        var (household, people) = await AddHouseholdAsync(scene.Church, "Quill", "Pat", "Sue");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, household);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-(intervalDays + 1)), people);
        return (scene, new Quills(rule, household, people));
    }

    private ILogConnectionService Logging(Scene scene, int loginId) => Visits(scene.Church, loginId).GetRequiredService<ILogConnectionService>();

    private static LogConnectionRequest QuickLogOf(MyVisitsRow row, int caregiver, Outcome outcome = Outcome.Completed) =>
        new(row.QuickLog!.VisiteeIds, caregiver, Today, row.QuickLog.KindId, row.QuickLog.ReasonId, outcome, null, null, null, row.Target.RuleId, null, null);

    [Fact]
    public async Task The_last_visit_is_the_last_completed_Connection_that_counted_while_the_Timeline_holds_every_Team_and_every_Outcome()
    {
        var (scene, quills) = await OverdueQuillsAsync(90);
        var counted = await scene.Church.AddConnectionAsync(scene.Cara, scene.Team, Today.AddDays(-100), quills.People[0]);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.OtherTeam, Today.AddDays(-5), Outcome.Completed, quills.People, kind: "Call");
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-30), Outcome.Attempted, [quills.People[0]]);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-2), Outcome.Declined, [quills.People[1]], kind: "Call");

        var row = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        Assert.Equal(CareState.Overdue, row.State);
        Assert.Equal(Today.AddDays(-91), row.LastVisit!.Date);
        Assert.Equal("Ben Yarrowby", row.LastVisit.CaregiverName);
        Assert.Equal(5, row.Connections.Count);
        Assert.Contains(row.Connections, c => c.ConnectionId == counted);
        Assert.Equal([Outcome.Completed, Outcome.Completed, Outcome.Attempted, Outcome.Completed, Outcome.Declined], row.Connections.OrderBy(c => c.Date).Select(c => c.Outcome).ToArray());
    }

    [Fact]
    public async Task A_Connection_of_a_Kind_the_Rule_does_not_accept_is_on_the_Timeline_but_is_not_the_last_visit()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-3), Outcome.Completed, quills.People, kind: "Call");

        var row = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        Assert.Equal(Today.AddDays(-366), row.LastVisit!.Date);
        Assert.Equal(CareState.Overdue, row.State);
        Assert.Single(row.Connections);
    }

    [Fact]
    public async Task The_Timeline_stops_at_the_Timeline_length_but_the_last_visit_is_returned_even_when_older()
    {
        var (scene, quills) = await OverdueQuillsAsync(365);

        var visits = await GetAsync(scene, scene.BenLogin);
        var row = visits.Main!.Rows.Single();

        Assert.Equal(12, visits.TimelineMonths);
        Assert.Empty(row.Connections);
        Assert.Equal(Today.AddDays(-366), row.LastVisit!.Date);
    }

    [Fact]
    public async Task A_row_names_its_Rule_and_what_the_Visit_button_records_for_the_Households_members()
    {
        var (scene, quills) = await OverdueQuillsAsync();

        var row = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        Assert.Equal(quills.Rule, row.Rule!.Id);
        Assert.Equal("Yearly visit", row.Rule.Name);
        Assert.Equal(["Visit"], row.Rule.KindNames);
        Assert.True(row.Rule.IsVisit);
        Assert.Equal(quills.People, row.QuickLog!.VisiteeIds.Order().ToArray());
        Assert.Equal(await scene.Church.KindIdAsync("Visit"), row.QuickLog.KindId);
        Assert.Equal(new CareRowTarget(quills.Rule, null, quills.Household, null), row.Target);
        Assert.Equal(quills.People[0], row.Subject.PersonId);
        Assert.Equal($"/people/{quills.People[0]}", row.Subject.PersonHref);
    }

    [Fact]
    public async Task A_row_for_a_single_Person_records_that_Person_and_a_Need_row_offers_no_quick_log()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Person visit", scene.Team, Unit.Person, 90);
        var (marlowes, marlowe) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo", "Kit");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, personId: marlowe[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, marlowes);
        await AddNeedAsync(scene.Church, marlowe[1], scene.Team, "A request");

        var rows = (await GetAsync(scene, scene.BenLogin)).Main!.Rows;

        Assert.True(rows[0].IsNeed);
        Assert.Null(rows[0].QuickLog);
        Assert.Null(rows[0].Rule);
        Assert.Equal([marlowe[0]], rows.Single(r => r.Rule is not null && r.Subject.Name == "Jo Marlowe").QuickLog!.VisiteeIds.ToArray());
    }

    [Fact]
    public async Task A_Household_covered_by_two_Rules_of_the_Team_is_two_rows_on_the_same_list()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        await AddRuleAsync(scene.Church, "Quarterly visit", scene.Team, Unit.Household, 90);

        var rows = (await GetAsync(scene, scene.BenLogin)).Main!.Rows;

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(quills.Household, r.Target.HouseholdId));
        Assert.Equal(["Quarterly visit", "Yearly visit"], rows.Select(r => r.Rule!.Name).Order().ToArray());
    }

    [Fact]
    public async Task A_Household_newly_covered_and_never_visited_is_not_Overdue_on_the_day_the_Rule_begins_covering_it()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365, tookEffectOn: Today);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);

        var row = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        Assert.Equal(CareState.Current, row.State);
        Assert.Equal(Today.AddDays(365), row.Due);
        Assert.Null(row.LastVisit);
    }

    [Fact]
    public async Task Pace_for_a_list_of_fifty_Households_under_a_yearly_Rule_is_about_one_visit_a_week()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        for (var i = 0; i < 50; i++)
        {
            var (household, _) = await AddHouseholdAsync(scene.Church, $"Family{i:D2}", $"Person{i:D2}");
            await AddStandingAsync(scene.Church, scene.Team, scene.Ben, household);
        }

        var main = (await GetAsync(scene, scene.BenLogin)).Main!;

        Assert.Equal(50, main.Rows.Count);
        Assert.Equal(50, main.Pace!.Held);
        Assert.True(main.Pace.AllHouseholds);
        Assert.False(main.Pace.AllPersons);
        Assert.True(main.Pace.AllVisits);
        Assert.Equal(7, main.Pace.DaysBetween);
        Assert.Equal(50, main.Pace.ConnectionsPerYear, 3);
    }

    [Fact]
    public async Task Pace_says_Connections_and_not_visits_when_a_Rule_accepts_a_Kind_other_than_Visit()
    {
        var scene = await SceneAsync();
        var call = await scene.Church.KindIdAsync("Call");
        await using (var context = scene.Church.Context())
        {
            var rule = new ChurchConnections.Domain.Settings.Rule
            {
                Name = "Calls", TeamId = scene.Team, Unit = Unit.Household, Continuity = Continuity.Any, IntervalDays = 30, TookEffectOn = Today.AddDays(-400),
                AcceptedKinds = [new() { KindId = call }],
                CoveredMembershipStatuses = [new() { MembershipStatusId = await scene.Church.MembershipStatusIdAsync("Member") }],
            };
            context.Rules.Add(rule);
            await context.SaveChangesAsync();
        }

        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);

        var row = (await GetAsync(scene, scene.BenLogin)).Main!;

        Assert.False(row.Pace!.AllVisits);
        Assert.False(row.Rows.Single().Rule!.IsVisit);
        Assert.Equal(["Call"], row.Rows.Single().Rule!.KindNames);
    }

    [Fact]
    public async Task A_completed_Connection_logged_today_makes_the_row_Current_and_marked_logged_today_and_records_this_Team()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        var row = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();
        Assert.False(row.IsLoggedToday);

        var saved = await Logging(scene, scene.BenLogin).LogAsync(QuickLogOf(row, scene.Ben));
        var after = await GetAsync(scene, scene.BenLogin, keep: [row.Key]);

        var updated = after.Main!.Rows.Single();
        Assert.Equal(row.Key, updated.Key);
        Assert.Equal(CareState.Current, updated.State);
        Assert.True(updated.IsLoggedToday);
        Assert.Equal(new MyVisitsCounts(0, 0, 0, 1), after.Main.Counts);
        Assert.Equal(scene.Team, saved.TeamId);
        await using var context = scene.Church.Context();
        Assert.Equal(scene.Team, (await context.Connections.SingleAsync(c => c.Id == saved.ConnectionId)).TeamId);
    }

    [Fact]
    public async Task An_attempted_Connection_shows_on_the_Timeline_and_leaves_the_row_as_it_was()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        var row = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        await Logging(scene, scene.BenLogin).LogAsync(QuickLogOf(row, scene.Ben, Outcome.Attempted));
        var updated = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        Assert.Equal(CareState.Overdue, updated.State);
        Assert.False(updated.IsLoggedToday);
        Assert.Equal(Outcome.Attempted, updated.Connections.Single().Outcome);
    }

    [Fact]
    public async Task The_Coordinator_logging_on_a_Caregivers_behalf_updates_that_Caregivers_row()
    {
        var (scene, _) = await OverdueQuillsAsync();
        var row = (await GetAsync(scene, scene.AdaLogin, caregiver: scene.Ben)).Main!.Rows.Single();

        await Logging(scene, scene.AdaLogin).LogAsync(QuickLogOf(row, scene.Ben));

        var updated = (await GetAsync(scene, scene.AdaLogin, caregiver: scene.Ben)).Main!.Rows.Single();
        Assert.True(updated.IsLoggedToday);
        Assert.Equal("Ben Yarrowby", updated.LastVisit!.CaregiverName);
    }

    [Fact]
    public async Task Changing_a_Households_Caregiver_moves_the_row_and_keeps_its_due_date_and_history()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        var before = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single();

        await MoveHouseholdAsync(scene.Church, scene.Team, quills.Household, scene.Cara);
        var after = await GetAsync(scene, scene.BenLogin);

        Assert.Empty(after.Main!.Rows);
        var moved = after.Others.Single(o => o.CaregiverId == scene.Cara).Rows.Single();
        Assert.Equal(before.Key, moved.Key);
        Assert.Equal(before.Due, moved.Due);
        Assert.Equal(before.LastVisit, moved.LastVisit);
        Assert.Equal(before.Connections.Count, moved.Connections.Count);
    }

    // ---------- Needs ----------

    private async Task<(Scene Scene, Quills Quills, int Need, MyVisitsRow NeedRow)> WithNeedAsync()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        var need = await AddNeedAsync(scene.Church, quills.People[1], scene.Team, "Needs a lift", reason: "Need");
        var rows = (await GetAsync(scene, scene.BenLogin)).Main!.Rows;
        return (scene, quills, need, rows.Single(r => r.IsNeed));
    }

    private async Task<LogConnectionRequest> FromNeedAsync(Scene scene, MyVisitsRow row, Outcome outcome) =>
        new([row.Subject.PersonId], scene.Ben, Today, await scene.Church.KindIdAsync("Visit"), await scene.Church.ReasonIdAsync("Need"), outcome, null, null, null, null, row.Target.NeedId, null);

    [Fact]
    public async Task A_Need_stays_open_after_a_completed_Connection_logged_from_the_Rule_row_or_after_an_attempted_or_declined_one_from_the_Need()
    {
        var (scene, _, need, needRow) = await WithNeedAsync();
        var ruleRow = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Single(r => !r.IsNeed);

        await Logging(scene, scene.BenLogin).LogAsync(QuickLogOf(ruleRow, scene.Ben));
        await Logging(scene, scene.BenLogin).LogAsync(await FromNeedAsync(scene, needRow, Outcome.Attempted));
        await Logging(scene, scene.BenLogin).LogAsync(await FromNeedAsync(scene, needRow, Outcome.Declined));

        var rows = (await GetAsync(scene, scene.BenLogin)).Main!.Rows;
        Assert.Equal($"need:{need}", rows[0].Key);
        Assert.False(rows[0].IsLoggedToday);
    }

    [Fact]
    public async Task A_Need_closes_when_a_completed_Connection_is_logged_from_it_and_a_kept_row_stays_with_Logged_today()
    {
        var (scene, _, need, needRow) = await WithNeedAsync();

        await Logging(scene, scene.BenLogin).LogAsync(await FromNeedAsync(scene, needRow, Outcome.Completed));

        var fresh = (await GetAsync(scene, scene.BenLogin)).Main!;
        Assert.DoesNotContain(fresh.Rows, r => r.IsNeed);
        Assert.Equal(0, fresh.Counts.Needs);
        var kept = (await GetAsync(scene, scene.BenLogin, keep: [needRow.Key])).Main!;
        var row = kept.Rows.Single(r => r.IsNeed);
        Assert.Equal($"need:{need}", row.Key);
        Assert.True(row.IsLoggedToday);
        Assert.Equal(0, kept.Counts.Needs);
    }

    [Fact]
    public async Task A_closed_Need_is_open_and_first_again_after_the_Connection_that_closed_it_is_changed_to_attempted_or_removed()
    {
        var (scene, _, need, needRow) = await WithNeedAsync();
        var saved = await Logging(scene, scene.BenLogin).LogAsync(await FromNeedAsync(scene, needRow, Outcome.Completed));
        var services = Visits(scene.Church, scene.BenLogin);
        var visit = await scene.Church.KindIdAsync("Visit");
        var reason = await scene.Church.ReasonIdAsync("Need");

        await services.GetRequiredService<IChangeConnectionService>().ChangeAsync(
            new ChangeConnectionRequest(saved.ConnectionId, [needRow.Subject.PersonId], scene.Ben, Today, visit, reason, Outcome.Attempted, null, null, null, null));
        Assert.Equal($"need:{need}", (await GetAsync(scene, scene.BenLogin)).Main!.Rows[0].Key);

        await services.GetRequiredService<IChangeConnectionService>().ChangeAsync(
            new ChangeConnectionRequest(saved.ConnectionId, [needRow.Subject.PersonId], scene.Ben, Today, visit, reason, Outcome.Completed, null, null, null, null));
        Assert.DoesNotContain(( await GetAsync(scene, scene.BenLogin)).Main!.Rows, r => r.IsNeed);

        await services.GetRequiredService<IRemoveConnectionService>().RemoveAsync(saved.ConnectionId);
        Assert.Equal($"need:{need}", (await GetAsync(scene, scene.BenLogin)).Main!.Rows[0].Key);
    }

    [Fact]
    public async Task A_Need_moves_with_the_Household_when_its_Caregiver_changes()
    {
        var (scene, quills, need, _) = await WithNeedAsync();

        await MoveHouseholdAsync(scene.Church, scene.Team, quills.Household, scene.Cara);

        var visits = await GetAsync(scene, scene.BenLogin);
        Assert.DoesNotContain(visits.Main!.Rows, r => r.IsNeed);
        Assert.Equal($"need:{need}", visits.Others.Single(o => o.CaregiverId == scene.Cara).Rows[0].Key);
    }

    // ---------- Privacy ----------

    [Fact]
    public async Task A_Sensitive_Circumstance_and_Reason_come_back_as_their_neutral_label_for_a_user_without_access_and_in_full_for_an_Admin()
    {
        var (scene, quills) = await OverdueQuillsAsync();
        await AddCircumstanceAsync(scene.Church, quills.People[0], "Grieving");
        await AddCircumstanceAsync(scene.Church, quills.People[1], "Home bound");
        var need = await AddNeedAsync(scene.Church, quills.People[0], scene.Team, "Would welcome a card", reason: "Bereavement");
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Reason);

        var viewer = (await GetAsync(scene, scene.CaraViewerLogin)).Others.Single(o => o.CaregiverId == scene.Ben).Rows;
        var admin = (await GetAsAdminAsync(scene)).Others.Single(o => o.CaregiverId == scene.Ben).Rows;

        var viewerNeed = viewer.Single(r => r.Need?.Id == need).Need!.Reason!;
        Assert.Equal("care need", viewerNeed.Label);
        Assert.True(viewerNeed.IsReplacement);
        Assert.Null(viewer.Single(r => r.Need?.Id == need).Need!.Text);
        var circumstances = viewer.Single(r => r.Rule is not null).Circumstances;
        Assert.Contains(circumstances, c => c.Item.IsReplacement && c.Item.Label == "care need");
        Assert.Contains(circumstances, c => c.Item.Label == "Home bound" && c.MemberName == "Sue");
        Assert.DoesNotContain(circumstances, c => c.Item.Label == "Grieving");
        Assert.Equal("Bereavement", admin.Single(r => r.Need?.Id == need).Need!.Reason!.Label);
        Assert.Equal("Would welcome a card", admin.Single(r => r.Need?.Id == need).Need!.Text);
        Assert.Contains(admin.Single(r => r.Rule is not null).Circumstances, c => c.Item.Label == "Grieving" && c.MemberName == "Pat");
    }
}
