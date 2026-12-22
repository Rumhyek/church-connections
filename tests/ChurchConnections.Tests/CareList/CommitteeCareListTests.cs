using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareList;

/// <summary>What the Care list of a Committee Team returns to the meeting.</summary>
public class CommitteeCareListTests : CareListTest
{
    private sealed record Scene(
        TestChurch Church, int Team, int Coordinator, int Ben, int Cara, int CoordinatorLogin, int BenLogin, int ViewerLogin, int OtherCoordinatorLogin);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var cara = await church.AddPersonAsync("Cara", "Zellmoor", status: "Inactive");
        var dev = await church.AddPersonAsync("Dev", "Quillham", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben, cara);
        await church.AddTeamAsync("Other Committee", TeamType.Committee, dev);
        return new Scene(church, team, ada, ben, cara,
            await AddLoginAsync(church, "ada@example.org", personId: ada),
            await AddLoginAsync(church, "ben@example.org", personId: ben),
            await AddLoginAsync(church, "viewer@example.org"),
            await AddLoginAsync(church, "dev@example.org", personId: dev));
    }

    private static Task<CommitteeCareList> ListAsync(IServiceProvider scope, int team, params string[] keep) =>
        scope.GetRequiredService<IGetCareListService>().GetAsync(team, keep);

    [Fact]
    public async Task A_rows_Rule_reads_with_the_same_sentence_as_in_Settings()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, intervalDays: 30);
        var late = await scene.Church.AddPersonAsync("Ema", "Shortlate");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-44), late);
        var admin = CallAsAdmin(scene.Church);

        var list = await ListAsync(admin, scene.Team);
        var shown = list.Rows.Single(r => r.Key == $"rule:{rule}:person:{late}").Rule!;
        var settings = (await admin.GetRequiredService<IGetRulesService>().GetAsync()).Teams.SelectMany(t => t.Rules).Single(r => r.Id == rule);

        Assert.Equal(settings.Sentence.Text, shown.Sentence);
        Assert.StartsWith("Every ", shown.Sentence);
    }

    [Fact]
    public async Task The_order_is_Needs_then_Overdue_by_Lateness_then_Due_soon_and_Current_rows_are_absent()
    {
        var scene = await SceneAsync();
        var shortRule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, intervalDays: 30);
        var longRule = await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, intervalDays: 365, coveredStatus: "Regular attender");
        var shortLate = await scene.Church.AddPersonAsync("Ema", "Shortlate");
        var longLate = await scene.Church.AddPersonAsync("Fin", "Longlate", status: "Regular attender");
        var dueSoon = await scene.Church.AddPersonAsync("Gil", "Duesoon");
        var current = await scene.Church.AddPersonAsync("Hope", "Current");
        var needy = await scene.Church.AddPersonAsync("Ivy", "Needy");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-44), shortLate);   // 14 days late on 30
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-379), longLate);   // 14 days late on 365
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-25), dueSoon);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-2), current);
        var need = await AddNeedAsync(scene.Church, needy, scene.Team, "Home from hospital");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-2), needy);
        var list = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        Assert.Equal(
            [$"need:{need}", $"rule:{shortRule}:person:{shortLate}", $"rule:{longRule}:person:{longLate}", $"rule:{shortRule}:person:{dueSoon}"],
            list.Rows.Select(r => r.Key).Take(4).ToArray());
        Assert.DoesNotContain(list.Rows, r => r.Key == $"rule:{shortRule}:person:{current}");
        Assert.Equal((1, 2, 1), (list.NeedCount, list.OverdueCount, list.DueSoonCount));
        Assert.Equal(4, list.Rows.Count);
    }

    [Fact]
    public async Task A_Household_Rule_gives_one_row_per_Household_and_a_Person_under_two_Rules_gives_two_rows()
    {
        var scene = await SceneAsync();
        var householdRule = await AddRuleAsync(scene.Church, "Household visit", scene.Team, Unit.Household, 90);
        var personRule = await AddRuleAsync(scene.Church, "Person visit", scene.Team, Unit.Person, 90);
        var household = await scene.Church.AddHouseholdAsync("Marlowe");
        await scene.Church.AddPersonAsync("Jo", "Marlowe", household);
        await scene.Church.AddPersonAsync("Kit", "Marlowe", household);

        var list = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        Assert.Single(list.Rows, r => r.Key == $"rule:{householdRule}:household:{household}");
        var householdRow = list.Rows.Single(r => r.Key == $"rule:{householdRule}:household:{household}");
        Assert.True(householdRow.Subject.IsHousehold);
        Assert.Equal("The Marlowe household", householdRow.Subject.Name);
        Assert.Equal(2, list.Rows.Count(r => r.Rule!.Id == personRule));
        Assert.All(list.Rows.Where(r => r.Rule!.Id == personRule), r => Assert.StartsWith("rule:" + personRule + ":person:", r.Key));
    }

    [Fact]
    public async Task The_Timeline_holds_Connections_from_other_Teams_stops_at_the_Timeline_length_and_the_last_completed_is_returned_even_when_older()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var visitee = await scene.Church.AddPersonAsync("Lee", "Fenwick");
        var otherTeam = await scene.Church.TeamIdAsync("Other Committee");
        var recent = await scene.Church.AddConnectionAsync(scene.Ben, otherTeam, Today.AddDays(-60), visitee);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-500), visitee);

        var row = (await ListAsync(CallAsAdmin(scene.Church), scene.Team)).Rows.Single(r => r.Subject.Name == "Lee Fenwick");

        Assert.Equal([recent], row.Connections.Select(c => c.ConnectionId).ToArray());
        Assert.Equal(Today.AddDays(-60), row.LastCompleted!.Date);
        Assert.Equal("Ben Yarrowby", row.LastCompleted.CaregiverName);
        Assert.Equal(1, row.CompletedInSpan);

        var older = await scene.Church.AddPersonAsync("Mo", "Oldmark");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-500), older);
        var olderRow = (await ListAsync(CallAsAdmin(scene.Church), scene.Team)).Rows.Single(r => r.Subject.Name == "Mo Oldmark");
        Assert.Empty(olderRow.Connections);
        Assert.Equal(Today.AddDays(-500), olderRow.LastCompleted!.Date);
        Assert.Equal(0, olderRow.CompletedInSpan);
    }

    [Fact]
    public async Task Attempted_and_declined_Connections_are_on_the_Timeline_and_do_not_make_the_row_Current()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var visitee = await scene.Church.AddPersonAsync("Nan", "Tryfield");
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-60), visitee);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-2), Outcome.Attempted, [visitee]);
        await AddConnectionAsync(scene.Church, scene.Cara, scene.Team, Today.AddDays(-1), Outcome.Declined, [visitee]);

        var row = (await ListAsync(CallAsAdmin(scene.Church), scene.Team)).Rows.Single(r => r.Subject.Name == "Nan Tryfield");

        Assert.Equal(CareState.Overdue, row.State);
        Assert.Equal([Outcome.Completed, Outcome.Attempted, Outcome.Declined], row.Connections.OrderBy(c => c.Date).Select(c => c.Outcome).ToArray());
        Assert.Equal(Outcome.Declined, row.LastAttempt!.Outcome);
    }

    [Fact]
    public async Task A_Sensitive_Circumstance_or_Reason_comes_back_as_its_neutral_label_for_a_user_without_access()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var grieving = await scene.Church.AddPersonAsync("Odo", "Mournley");
        await AddCircumstanceAsync(scene.Church, grieving, "Grieving");
        await AddCircumstanceAsync(scene.Church, grieving, "Home bound");
        var need = await AddNeedAsync(scene.Church, grieving, scene.Team, "Would welcome a card", reason: "Bereavement");
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Reason);

        var viewer = await ListAsync(Call(scene.Church, scene.ViewerLogin), scene.Team);
        var admin = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        var viewerRow = viewer.Rows.Single(r => r.Need?.Id == need);
        Assert.Equal("care need", viewerRow.Need!.Reason!.Label);
        Assert.True(viewerRow.Need.Reason.IsReplacement);
        Assert.Null(viewerRow.Need.Text);
        var circumstances = viewer.Rows.First(r => r.Rule is not null && r.Subject.Name == "Odo Mournley").Circumstances;
        Assert.Contains(circumstances, c => c.Item.Label == "care need" && c.Item.IsReplacement);
        Assert.Contains(circumstances, c => c.Item.Label == "Home bound");
        Assert.DoesNotContain(circumstances, c => c.Item.Label == "Grieving");
        Assert.Equal("Bereavement", admin.Rows.Single(r => r.Need?.Id == need).Need!.Reason!.Label);
        Assert.Equal("Would welcome a card", admin.Rows.Single(r => r.Need?.Id == need).Need!.Text);
    }

    [Fact]
    public async Task Circumstances_are_hidden_entirely_from_a_user_whose_Role_may_not_see_the_field()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var person = await scene.Church.AddPersonAsync("Pia", "Hiddenmoor");
        await AddCircumstanceAsync(scene.Church, person, "Home bound");

        var row = (await ListAsync(Call(scene.Church, scene.ViewerLogin), scene.Team)).Rows.Single(r => r.Subject.Name == "Pia Hiddenmoor");

        Assert.Empty(row.Circumstances);
    }

    [Fact]
    public async Task A_Need_that_belongs_to_another_Team_is_not_among_this_Teams_rows()
    {
        var scene = await SceneAsync();
        var person = await scene.Church.AddPersonAsync("Quin", "Elsewhere");
        var otherTeam = await scene.Church.TeamIdAsync("Other Committee");
        await AddNeedAsync(scene.Church, person, otherTeam, "Belongs elsewhere");
        var mine = await AddNeedAsync(scene.Church, person, scene.Team, "Belongs here");

        var list = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        Assert.Equal([mine], list.Rows.Where(r => r.Need is not null).Select(r => r.Need!.Id).ToArray());
    }

    [Fact]
    public async Task A_Person_newly_covered_and_never_visited_is_not_Overdue_on_the_day_the_Rule_begins_covering_them()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, tookEffectOn: Today);
        await scene.Church.AddPersonAsync("Rae", "Newlycovered");

        var list = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        Assert.Empty(list.Rows);
    }

    [Fact]
    public async Task An_Assignment_made_long_ago_is_still_on_its_row()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var person = await scene.Church.AddPersonAsync("Sol", "Standsfast");
        var target = new CareRowTarget(rule, person, null, null);
        await Call(scene.Church, scene.CoordinatorLogin).GetRequiredService<IMakeAssignmentService>().MakeAsync(scene.Team, target, scene.Cara);

        Clock.Advance(TimeSpan.FromDays(40));
        var row = (await ListAsync(Call(scene.Church, scene.ViewerLogin), scene.Team)).Rows.Single(r => r.Subject.Name == "Sol Standsfast");

        Assert.Equal(scene.Cara, row.GoingCaregiverId);
        Assert.Equal("Cara Zellmoor", row.GoingCaregiverName);
        Assert.Null(row.Suggestion);
    }

    [Fact]
    public async Task Each_Caregivers_count_equals_the_Assignments_they_hold_in_Team_order()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var one = await scene.Church.AddPersonAsync("Tam", "Alpha");
        var two = await scene.Church.AddPersonAsync("Uma", "Bravo");
        var three = await scene.Church.AddPersonAsync("Val", "Charlie");
        var make = Call(scene.Church, scene.CoordinatorLogin).GetRequiredService<IMakeAssignmentService>();
        await make.MakeAsync(scene.Team, new CareRowTarget(rule, one, null, null), scene.Cara);
        await make.MakeAsync(scene.Team, new CareRowTarget(rule, two, null, null), scene.Cara);
        await make.MakeAsync(scene.Team, new CareRowTarget(rule, three, null, null), scene.Ben);

        var list = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        Assert.Equal(["Ada Wrenfield", "Ben Yarrowby", "Cara Zellmoor"], list.Caregivers.Select(c => c.Name).ToArray());
        Assert.Equal([0, 1, 2], list.Caregivers.Select(c => c.Held).ToArray());
        Assert.Equal(["AW", "BY", "CZ"], list.Caregivers.Select(c => c.Initials).ToArray());
    }

    [Fact]
    public async Task A_row_with_no_one_going_carries_a_Suggestion_with_its_reason_and_never_assigns()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, continuity: Continuity.SameCaregiver);
        var person = await scene.Church.AddPersonAsync("Wes", "Sameface");
        await scene.Church.AddConnectionAsync(scene.Cara, scene.Team, Today.AddDays(-50), person);

        var row = (await ListAsync(CallAsAdmin(scene.Church), scene.Team)).Rows.Single(r => r.Subject.Name == "Wes Sameface");

        Assert.Equal(scene.Cara, row.Suggestion!.CaregiverId);
        Assert.Equal("Cara Zellmoor", row.Suggestion.CaregiverName);
        Assert.Equal("went last time", row.Suggestion.Reason);
        Assert.Null(row.GoingCaregiverId);
    }

    [Fact]
    public async Task Who_may_assign_is_this_Teams_Coordinator_and_an_Admin_even_when_the_Coordinators_Role_is_Viewer()
    {
        var scene = await SceneAsync();

        Assert.True((await ListAsync(Call(scene.Church, scene.CoordinatorLogin), scene.Team)).MayAssign);
        Assert.True((await ListAsync(CallAsAdmin(scene.Church), scene.Team)).MayAssign);
        Assert.False((await ListAsync(Call(scene.Church, scene.BenLogin), scene.Team)).MayAssign);
        Assert.False((await ListAsync(Call(scene.Church, scene.OtherCoordinatorLogin), scene.Team)).MayAssign);
        Assert.False((await ListAsync(Call(scene.Church, scene.ViewerLogin), scene.Team)).MayAssign);
    }

    [Fact]
    public async Task Who_may_log_from_a_row_is_this_Teams_Coordinator_Caregivers_and_Admins_and_not_a_Caregiver_of_another_Team()
    {
        var scene = await SceneAsync();

        Assert.True((await ListAsync(Call(scene.Church, scene.CoordinatorLogin), scene.Team)).MayLog);
        Assert.True((await ListAsync(Call(scene.Church, scene.BenLogin), scene.Team)).MayLog);
        Assert.True((await ListAsync(CallAsAdmin(scene.Church), scene.Team)).MayLog);
        Assert.False((await ListAsync(Call(scene.Church, scene.OtherCoordinatorLogin), scene.Team)).MayLog);
        Assert.False((await ListAsync(Call(scene.Church, scene.ViewerLogin), scene.Team)).MayLog);
    }

    [Fact]
    public async Task The_header_names_the_Team_the_month_and_the_Timeline_length()
    {
        var scene = await SceneAsync();

        var list = await ListAsync(CallAsAdmin(scene.Church), scene.Team);

        Assert.Equal("Test Committee", list.TeamName);
        Assert.Equal("December 2026", list.Period);
        Assert.Equal(12, list.TimelineMonths);
        Assert.Equal(Today, list.Today);
    }

    [Fact]
    public async Task A_Standing_Team_a_missing_Team_and_another_churchs_Team_are_refused_as_arguments()
    {
        var scene = await SceneAsync();
        var standing = await scene.Church.AddTeamAsync("Test Standing", TeamType.Standing, scene.Ben);
        var other = await NewChurchAsync("Second Invented Church");
        var foreign = await other.AddTeamAsync("Foreign Committee", TeamType.Committee);
        var admin = CallAsAdmin(scene.Church);

        await Assert.ThrowsAsync<ArgumentException>(() => ListAsync(admin, standing));
        await Assert.ThrowsAsync<ArgumentException>(() => ListAsync(admin, 987654));
        await Assert.ThrowsAsync<ArgumentException>(() => ListAsync(admin, foreign));
    }

    [Fact]
    public async Task A_Role_without_See_Care_lists_is_refused()
    {
        var scene = await SceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Insight only", Permission.SeeInsights);
        var login = await AddLoginAsync(scene.Church, "insight@example.org", roleId: role);

        await Assert.ThrowsAsync<NotPermittedException>(() => ListAsync(Call(scene.Church, login), scene.Team));
    }

    [Fact]
    public async Task A_row_logged_today_is_kept_for_the_page_marked_with_who_logged_it_and_leaves_the_next_fresh_read()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team);
        var person = await scene.Church.AddPersonAsync("Xan", "Loggedtoday");
        var key = $"rule:{rule}:person:{person}";
        await Call(scene.Church, scene.CoordinatorLogin).GetRequiredService<IMakeAssignmentService>()
            .MakeAsync(scene.Team, new CareRowTarget(rule, person, null, null), scene.Ben);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today, person);

        var fresh = await ListAsync(CallAsAdmin(scene.Church), scene.Team);
        var kept = await ListAsync(CallAsAdmin(scene.Church), scene.Team, key);

        Assert.DoesNotContain(fresh.Rows, r => r.Key == key);
        var row = kept.Rows.Single(r => r.Key == key);
        Assert.Equal("Ben Yarrowby", row.LoggedTodayCaregiverName);
        Assert.Equal(scene.Ben, row.LoggedTodayCaregiverId);
        Assert.Equal(CareState.Current, row.State);
        Assert.Null(row.GoingCaregiverId);
    }

    [Fact]
    public async Task A_Need_closed_by_a_completed_Connection_today_is_kept_and_one_closed_earlier_is_not()
    {
        var scene = await SceneAsync();
        var person = await scene.Church.AddPersonAsync("Yul", "Needclosed");
        var closedToday = await AddNeedAsync(scene.Church, person, scene.Team, "Closed today");
        var closedEarlier = await AddNeedAsync(scene.Church, person, scene.Team, "Closed earlier");
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today, Outcome.Completed, [person], closedToday);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-2), Outcome.Completed, [person], closedEarlier);

        var kept = await ListAsync(CallAsAdmin(scene.Church), scene.Team, $"need:{closedToday}", $"need:{closedEarlier}");

        var row = Assert.Single(kept.Rows);
        Assert.Equal(closedToday, row.Need!.Id);
        Assert.Equal("Ben Yarrowby", row.LoggedTodayCaregiverName);
        Assert.Equal(scene.Ben, row.LoggedTodayCaregiverId);
    }
}
