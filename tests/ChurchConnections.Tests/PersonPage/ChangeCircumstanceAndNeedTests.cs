using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.PersonPage;

/// <summary>The writing Services of the Person page: who may call them, what they refuse and what the next read shows.</summary>
public class ChangeCircumstanceAndNeedTests : PersonPageTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Quin, int Eli, int Cal, int QuinLogin, int EliLogin, int CalLogin, int ViewerLogin);

    /// <summary>
    /// Quin coordinates We Care Committee and Eli coordinates Elders; Cal is a Caregiver on Elders who coordinates nothing; a
    /// plain Viewer has no Person.
    /// </summary>
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        var eli = await church.AddPersonAsync("Eli", "Fenwick");
        var cal = await church.AddPersonAsync("Cal", "Dunmere");
        await AddCaregiverAsync(church, "We Care Committee", quin, coordinator: true);
        await AddCaregiverAsync(church, "Elders", eli, coordinator: true);
        await AddCaregiverAsync(church, "Elders", cal);
        return new Scene(
            church, olga, quin, eli, cal,
            await AddLoginAsync(church, "quin@example.org", personId: quin),
            await AddLoginAsync(church, "eli@example.org", personId: eli),
            await AddLoginAsync(church, "cal@example.org", personId: cal),
            await AddLoginAsync(church, "viewer@example.org"));
    }

    private static T Use<T>(IServiceProvider scope) where T : notnull => scope.GetRequiredService<T>();

    private async Task<TimelineSnapshot> TimelineOfAsync(Scene scene, IServiceProvider scope)
    {
        var timeline = await Use<IGetPersonTimelineService>(scope).GetAsync(scene.Olga);
        return new TimelineSnapshot(timeline!.Bands.Select(b => (b.Label, b.Start, b.End)).ToList());
    }

    private sealed record TimelineSnapshot(List<(string Label, DateOnly Start, DateOnly End)> Bands);

    // ---------- Circumstances ----------

    [Fact]
    public async Task Adding_a_temporary_Circumstance_sets_its_review_date_from_the_types_default_period_and_adding_an_ongoing_one_sets_none()
    {
        var scene = await SceneAsync();
        var add = Use<IAddCircumstanceService>(AsAdmin(scene.Church));

        Assert.Equal(PersonEditOutcome.Done, await add.AddAsync(scene.Olga, await scene.Church.CircumstanceTypeIdAsync("In hospital")));
        Assert.Equal(PersonEditOutcome.Done, await add.AddAsync(scene.Olga, await scene.Church.CircumstanceTypeIdAsync("Home bound")));

        var circumstances = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances;
        var temporary = circumstances.Single(c => c.Name == "In hospital");
        var ongoing = circumstances.Single(c => c.Name == "Home bound");
        Assert.Equal((Today, Today.AddDays(14), true), (temporary.Began, temporary.ReviewDate, temporary.IsTemporary));
        Assert.Equal((Today, null, false), (ongoing.Began, ongoing.ReviewDate, ongoing.IsTemporary));
    }

    [Fact]
    public async Task Adding_a_Circumstance_the_Person_already_has_is_refused_and_an_unknown_one_is_not_found()
    {
        var scene = await SceneAsync();
        var add = Use<IAddCircumstanceService>(AsAdmin(scene.Church));
        var typeId = await scene.Church.CircumstanceTypeIdAsync("Home bound");
        await add.AddAsync(scene.Olga, typeId);

        Assert.Equal(PersonEditOutcome.AlreadyHeld, await add.AddAsync(scene.Olga, typeId));
        Assert.Equal(PersonEditOutcome.NotFound, await add.AddAsync(scene.Olga, 999_999));
        Assert.Equal(PersonEditOutcome.NotFound, await add.AddAsync(999_999, typeId));
        Assert.Single((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances);
    }

    [Fact]
    public async Task A_Circumstance_that_was_ended_can_be_added_again()
    {
        var scene = await SceneAsync();
        var typeId = await scene.Church.CircumstanceTypeIdAsync("Home bound");
        var id = await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound", start: Today.AddDays(-30));
        await Use<IEndCircumstanceService>(AsAdmin(scene.Church)).EndAsync(id);

        Assert.Equal(PersonEditOutcome.Done, await Use<IAddCircumstanceService>(AsAdmin(scene.Church)).AddAsync(scene.Olga, typeId));
    }

    [Fact]
    public async Task Extending_counts_from_the_review_date_when_it_is_ahead_and_from_today_when_it_has_passed()
    {
        var scene = await SceneAsync();
        var ahead = await AddCircumstanceAsync(scene.Church, scene.Olga, "In hospital", start: Today.AddDays(-5), review: Today.AddDays(3));
        var passed = await AddCircumstanceAsync(scene.Church, scene.Olga, "Grieving", start: Today.AddDays(-90), review: Today.AddDays(-10));
        var extend = Use<IExtendCircumstanceService>(AsAdmin(scene.Church));

        Assert.Equal(PersonEditOutcome.Done, await extend.ExtendAsync(ahead));
        Assert.Equal(PersonEditOutcome.Done, await extend.ExtendAsync(passed));

        var circumstances = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances;
        Assert.Equal(Today.AddDays(3 + 14), circumstances.Single(c => c.Name == "In hospital").ReviewDate);
        Assert.Equal(Today.AddDays(60), circumstances.Single(c => c.Name == "Grieving").ReviewDate);
    }

    [Fact]
    public async Task Extending_an_ongoing_Circumstance_is_refused_as_not_temporary_and_an_unknown_one_is_not_found()
    {
        var scene = await SceneAsync();
        var ongoing = await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound");
        var extend = Use<IExtendCircumstanceService>(AsAdmin(scene.Church));

        Assert.Equal(PersonEditOutcome.NotTemporary, await extend.ExtendAsync(ongoing));
        Assert.Equal(PersonEditOutcome.NotFound, await extend.ExtendAsync(999_999));
    }

    [Fact]
    public async Task Ending_a_Circumstance_removes_it_from_the_current_list_and_keeps_it_in_the_Timelines_bands_with_its_end_date()
    {
        var scene = await SceneAsync();
        var id = await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound", start: Today.AddDays(-20));
        Assert.Single((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances);

        Assert.Equal(PersonEditOutcome.Done, await Use<IEndCircumstanceService>(AsAdmin(scene.Church)).EndAsync(id));

        Assert.Empty((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances);
        var band = Assert.Single((await TimelineOfAsync(scene, AsAdmin(scene.Church))).Bands);
        Assert.Equal(("Home bound", Today.AddDays(-20), Today.AddDays(-1)), band);
        await using var context = scene.Church.Context();
        Assert.Equal(Today.AddDays(-1), (await context.Circumstances.SingleAsync(c => c.Id == id)).EndDate);
        Assert.Equal(PersonEditOutcome.NotFound, await Use<IEndCircumstanceService>(AsAdmin(scene.Church)).EndAsync(id));
    }

    [Fact]
    public async Task Ending_a_Circumstance_that_a_Rule_selects_on_changes_which_Rules_cover_the_Person_on_the_next_read()
    {
        var scene = await SceneAsync();
        var id = await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound");
        Assert.Contains((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Rules, r => r.RuleName == "Monthly home bound visit");

        await Use<IEndCircumstanceService>(AsAdmin(scene.Church)).EndAsync(id);

        var page = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        Assert.DoesNotContain(page.Rules, r => r.RuleName == "Monthly home bound visit");
    }

    [Fact]
    public async Task The_Circumstance_and_Preference_Services_accept_the_Coordinator_of_any_Team_and_an_Admin()
    {
        var scene = await SceneAsync();
        var typeId = await scene.Church.CircumstanceTypeIdAsync("Home bound");
        var inHospital = await scene.Church.CircumstanceTypeIdAsync("In hospital");
        var surgery = await scene.Church.CircumstanceTypeIdAsync("Recovering from surgery");

        // Olga is on none of Quin's or Eli's Teams' Rules by Circumstance, and neither Team need cover her.
        Assert.Equal(PersonEditOutcome.Done, await Use<IAddCircumstanceService>(As(scene.Church, scene.QuinLogin)).AddAsync(scene.Olga, typeId));
        Assert.Equal(PersonEditOutcome.Done, await Use<IAddCircumstanceService>(As(scene.Church, scene.EliLogin)).AddAsync(scene.Olga, inHospital));
        Assert.Equal(PersonEditOutcome.Done, await Use<IAddCircumstanceService>(AsAdmin(scene.Church)).AddAsync(scene.Olga, surgery));
        Assert.Equal(PersonEditOutcome.Done, await Use<ISetPreferenceService>(As(scene.Church, scene.QuinLogin)).SetAsync(scene.Olga, PreferenceKind.DifferentPeople, null));
        Assert.Equal(PersonEditOutcome.Done, await Use<ISetPreferenceService>(As(scene.Church, scene.EliLogin)).SetAsync(scene.Olga, PreferenceKind.FamiliarCaregiver, null));
        Assert.Equal(PersonEditOutcome.Done, await Use<ISetPreferenceService>(AsAdmin(scene.Church)).SetAsync(scene.Olga, null, null));
    }

    [Fact]
    public async Task A_change_to_a_Circumstance_writes_an_audit_row()
    {
        var scene = await SceneAsync();
        await Use<IAddCircumstanceService>(AsAdmin(scene.Church)).AddAsync(scene.Olga, await scene.Church.CircumstanceTypeIdAsync("In hospital"));
        var id = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances.Single().Id;
        await Use<IExtendCircumstanceService>(As(scene.Church, scene.QuinLogin)).ExtendAsync(id);
        await Use<IEndCircumstanceService>(As(scene.Church, scene.QuinLogin)).EndAsync(id);

        await using var context = scene.Church.Context();
        var entries = await context.AuditEntries.Where(e => e.RecordType == "Circumstance" && e.RecordId == id).OrderBy(e => e.Id).ToListAsync();

        Assert.Equal([AuditAction.Added, AuditAction.Changed, AuditAction.Changed], entries.Select(e => e.Action));
        Assert.Equal(scene.QuinLogin, entries[^1].LoginId);
    }

    // ---------- Needs ----------

    [Fact]
    public async Task Raising_a_Need_with_blank_text_no_Team_or_no_Reason_is_refused_and_a_raised_Need_appears_open_with_its_Team_and_Reason()
    {
        var scene = await SceneAsync();
        var raise = Use<IRaiseNeedService>(AsAdmin(scene.Church));
        var team = await scene.Church.TeamIdAsync("We Care Committee");
        var reason = await scene.Church.ReasonIdAsync("Hospital");

        Assert.Equal(PersonEditOutcome.Incomplete, await raise.RaiseAsync(scene.Olga, "   ", team, reason));
        Assert.Equal(PersonEditOutcome.Incomplete, await raise.RaiseAsync(scene.Olga, "Bring the post", 0, reason));
        Assert.Equal(PersonEditOutcome.Incomplete, await raise.RaiseAsync(scene.Olga, "Bring the post", team, 0));
        Assert.Equal(PersonEditOutcome.NotFound, await raise.RaiseAsync(scene.Olga, "Bring the post", 999_999, reason));
        Assert.Empty((await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds);

        Assert.Equal(PersonEditOutcome.Done, await raise.RaiseAsync(scene.Olga, "  Bring the post ", team, reason));

        var need = Assert.Single((await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds);
        Assert.Equal(("Bring the post", "Hospital", "We Care Committee", Today), (need.Text, need.Reason!.Label, need.TeamName, need.RaisedOn));
    }

    [Fact]
    public async Task A_Teams_Coordinator_raises_a_Need_for_that_Team_and_is_refused_for_a_Team_they_do_not_coordinate_and_an_Admin_raises_one_for_any_Team()
    {
        var scene = await SceneAsync();
        var weCare = await scene.Church.TeamIdAsync("We Care Committee");
        var elders = await scene.Church.TeamIdAsync("Elders");
        var reason = await scene.Church.ReasonIdAsync("Hospital");
        var quin = Use<IRaiseNeedService>(As(scene.Church, scene.QuinLogin));

        Assert.Equal(PersonEditOutcome.Done, await quin.RaiseAsync(scene.Olga, "Bring the post", weCare, reason));
        await Assert.ThrowsAsync<NotPermittedException>(() => quin.RaiseAsync(scene.Olga, "Ring the elders", elders, reason));
        Assert.Equal(PersonEditOutcome.Done, await Use<IRaiseNeedService>(AsAdmin(scene.Church)).RaiseAsync(scene.Olga, "Ring the elders", elders, reason));
        Assert.Equal(2, (await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds.Count);
    }

    [Fact]
    public async Task Closing_a_Need_removes_it_from_the_open_list_and_keeps_the_row_and_only_its_Teams_Coordinator_or_an_Admin_may()
    {
        var scene = await SceneAsync();
        var first = await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Hospital", "Bring the post");
        var second = await AddNeedAsync(scene.Church, scene.Olga, "We Care Committee", "Hospital", "Mow the lawn");

        await Assert.ThrowsAsync<NotPermittedException>(() => Use<ICloseNeedService>(As(scene.Church, scene.EliLogin)).CloseAsync(first));
        Assert.Equal(PersonEditOutcome.Done, await Use<ICloseNeedService>(As(scene.Church, scene.QuinLogin)).CloseAsync(first));
        Assert.Equal(PersonEditOutcome.Done, await Use<ICloseNeedService>(AsAdmin(scene.Church)).CloseAsync(second));

        Assert.Empty((await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds);
        await using var context = scene.Church.Context();
        var row = await context.Needs.SingleAsync(n => n.Id == first);
        Assert.Equal((Today, scene.QuinLogin), (row.ClosedOn, row.ClosedByLoginId));
        Assert.Equal(PersonEditOutcome.NotFound, await Use<ICloseNeedService>(AsAdmin(scene.Church)).CloseAsync(first));
    }

    // ---------- Preference ----------

    [Fact]
    public async Task Setting_each_kind_of_Preference_and_clearing_it_is_reflected_on_the_next_read()
    {
        var scene = await SceneAsync();
        var set = Use<ISetPreferenceService>(AsAdmin(scene.Church));

        foreach (var kind in new[] { PreferenceKind.FamiliarCaregiver, PreferenceKind.DifferentPeople })
        {
            Assert.Equal(PersonEditOutcome.Done, await set.SetAsync(scene.Olga, kind, 12345));
            var preference = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Preference!;
            Assert.Equal((kind, null), (preference.Kind, preference.NamedCaregiver));
        }

        Assert.Equal(PersonEditOutcome.Done, await set.SetAsync(scene.Olga, PreferenceKind.NamedCaregiver, scene.Cal));
        var named = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Preference!;
        Assert.Equal((PreferenceKind.NamedCaregiver, scene.Cal), (named.Kind, named.NamedCaregiver!.Id));

        Assert.Equal(PersonEditOutcome.Done, await set.SetAsync(scene.Olga, null, null));
        Assert.Null((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Preference);
        Assert.Equal(PersonEditOutcome.Done, await set.SetAsync(scene.Olga, null, null));
    }

    [Fact]
    public async Task A_named_Caregiver_who_is_not_a_Caregiver_or_is_the_Person_themselves_is_refused()
    {
        var scene = await SceneAsync();
        var set = Use<ISetPreferenceService>(AsAdmin(scene.Church));

        Assert.Equal(PersonEditOutcome.NotACaregiver, await set.SetAsync(scene.Olga, PreferenceKind.NamedCaregiver, scene.Olga));
        Assert.Equal(PersonEditOutcome.NotACaregiver, await set.SetAsync(scene.Olga, PreferenceKind.NamedCaregiver, null));
        var notCaregiver = await scene.Church.AddPersonAsync("Dee", "Elsewhere");
        Assert.Equal(PersonEditOutcome.NotACaregiver, await set.SetAsync(scene.Olga, PreferenceKind.NamedCaregiver, notCaregiver));
        Assert.Null((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Preference);
        Assert.Equal(PersonEditOutcome.NotFound, await set.SetAsync(999_999, PreferenceKind.DifferentPeople, null));
    }

    // ---------- Membership status ----------

    [Fact]
    public async Task Setting_the_Membership_status_is_accepted_from_an_Admin_and_refused_from_a_Coordinator()
    {
        var scene = await SceneAsync();
        var attender = await scene.Church.MembershipStatusIdAsync("Regular attender");

        await Assert.ThrowsAsync<NotPermittedException>(() => Use<ISetMembershipStatusService>(As(scene.Church, scene.QuinLogin)).SetAsync(scene.Olga, attender));
        Clock.Advance(TimeSpan.FromDays(3));
        Assert.Equal(PersonEditOutcome.Done, await Use<ISetMembershipStatusService>(AsAdmin(scene.Church)).SetAsync(scene.Olga, attender));

        var page = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        Assert.Equal("Regular attender", page.MembershipStatus);
        await using var context = scene.Church.Context();
        Assert.Equal(Today.AddDays(3), (await context.Persons.SingleAsync(p => p.Id == scene.Olga)).MembershipStatusSetOn);
        Assert.Equal(PersonEditOutcome.NotFound, await Use<ISetMembershipStatusService>(AsAdmin(scene.Church)).SetAsync(scene.Olga, 999_999));
    }

    [Fact]
    public async Task A_change_to_or_from_an_active_status_changes_which_Rules_cover_the_Person_or_whether_they_are_Uncovered()
    {
        var scene = await SceneAsync();
        var set = Use<ISetMembershipStatusService>(AsAdmin(scene.Church));
        Assert.Contains((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Rules, r => r.RuleName == "Yearly Elder visit");

        await set.SetAsync(scene.Olga, await scene.Church.MembershipStatusIdAsync("Regular attender"));
        var attender = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        Assert.Empty(attender.Rules);
        Assert.True(attender.IsUncovered);

        await set.SetAsync(scene.Olga, await scene.Church.MembershipStatusIdAsync("Moved away"));
        var movedAway = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        Assert.Empty(movedAway.Rules);
        Assert.False(movedAway.IsUncovered);

        await set.SetAsync(scene.Olga, await scene.Church.MembershipStatusIdAsync("Member"));
        Assert.Contains((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Rules, r => r.RuleName == "Yearly Elder visit");
    }

    // ---------- Refusals ----------

    [Fact]
    public async Task Every_writing_Service_refuses_a_Viewer_and_a_Caregiver_with_a_Login_who_coordinates_no_Team()
    {
        var scene = await SceneAsync();
        var circumstance = await AddCircumstanceAsync(scene.Church, scene.Olga, "In hospital", review: Today.AddDays(5));
        var need = await AddNeedAsync(scene.Church, scene.Olga, "Elders", "Hospital", "Ring the elders");
        var team = await scene.Church.TeamIdAsync("Elders");
        var reason = await scene.Church.ReasonIdAsync("Hospital");
        var status = await scene.Church.MembershipStatusIdAsync("Moved away");
        var type = await scene.Church.CircumstanceTypeIdAsync("Home bound");

        foreach (var login in new[] { scene.ViewerLogin, scene.CalLogin })
        {
            var scope = As(scene.Church, login);
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<IAddCircumstanceService>(scope).AddAsync(scene.Olga, type));
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<IEndCircumstanceService>(scope).EndAsync(circumstance));
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<IExtendCircumstanceService>(scope).ExtendAsync(circumstance));
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<IRaiseNeedService>(scope).RaiseAsync(scene.Olga, "Bring the post", team, reason));
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<ICloseNeedService>(scope).CloseAsync(need));
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<ISetPreferenceService>(scope).SetAsync(scene.Olga, PreferenceKind.DifferentPeople, null));
            await Assert.ThrowsAsync<NotPermittedException>(() => Use<ISetMembershipStatusService>(scope).SetAsync(scene.Olga, status));
        }

        var page = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        Assert.Single(page.Circumstances);
        Assert.Single(page.OpenNeeds);
        Assert.Null(page.Preference);
    }

    [Fact]
    public async Task A_call_with_no_signed_in_Login_is_refused_by_every_Service()
    {
        var scene = await SceneAsync();
        var nobody = As(scene.Church, null);

        await Assert.ThrowsAsync<NotPermittedException>(() => Use<IGetPersonService>(nobody).GetAsync(scene.Olga));
        await Assert.ThrowsAsync<NotPermittedException>(() => Use<IGetPersonTimelineService>(nobody).GetAsync(scene.Olga));
        await Assert.ThrowsAsync<NotPermittedException>(() => Use<IAddCircumstanceService>(nobody).AddAsync(scene.Olga, 1));
        await Assert.ThrowsAsync<NotPermittedException>(() => Use<ICloseNeedService>(nobody).CloseAsync(1));
    }
}
