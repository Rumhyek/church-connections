using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Tests.Data;

namespace ChurchConnections.Tests.Timelines;

/// <summary>What is on each row of the Timelines table: marks, bands, the last completed Connection, and what privacy lets through.</summary>
public class GetTimelinesRowTests : TimelinesTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Rue, int Quin, int QuinLogin);

    // Olga is home bound, which puts her on the We Care Committee; Quin coordinates that Committee; Rue is on no Committee set.
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        await AddCaregiverAsync(church, "Elders", rue);
        await AddCaregiverAsync(church, "We Care Committee", quin, coordinator: true);
        await AddCircumstanceAsync(church, olga, "Home bound", start: Today.AddDays(-60));
        return new Scene(church, olga, rue, quin, await AddLoginAsync(church, "quin@example.org", personId: quin));
    }

    private static TimelinePerson RowOf(TimelineTable table, int personId) => table.Rows.Single(r => r.PersonId == personId);

    [Fact]
    public async Task A_row_holds_every_Connection_with_the_Person_from_any_Team_whatever_its_Outcome_and_not_a_removed_one()
    {
        var scene = await SceneAsync();
        var elders = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-40), [scene.Olga], reason: "Elder visit");
        var weCare = await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-10), [scene.Olga], outcome: Outcome.Attempted);
        var declined = await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-9), [scene.Olga], outcome: Outcome.Declined);
        var removed = await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-3), [scene.Olga]);
        await RemoveConnectionAsync(scene.Church, removed);
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-5), [scene.Rue]);

        var row = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone), scene.Olga);

        Assert.Equal([elders, weCare, declined], row.Marks.Select(m => m.ConnectionId));
        Assert.Equal([Outcome.Completed, Outcome.Attempted, Outcome.Declined], row.Marks.Select(m => m.Outcome));
        Assert.Equal(("Visit", "Rue Dunmere"), (row.Marks[0].KindName, row.Marks[0].CaregiverName));
    }

    [Fact]
    public async Task A_Connection_with_two_Visitees_is_a_mark_on_both_rows()
    {
        var scene = await SceneAsync();
        var shared = await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-10), [scene.Olga, scene.Rue]);

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone);

        Assert.Equal([shared], RowOf(table, scene.Olga).Marks.Select(m => m.ConnectionId));
        Assert.Equal([shared], RowOf(table, scene.Rue).Marks.Select(m => m.ConnectionId));
    }

    [Fact]
    public async Task A_Connection_older_than_the_span_is_not_a_mark_but_is_still_the_last_completed_Connection()
    {
        var scene = await SceneAsync();
        var date = Today.AddMonths(-14);
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", date, [scene.Olga], reason: "Elder visit", kind: "Call");

        var row = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone, span: 12), scene.Olga);

        Assert.Empty(row.Marks);
        Assert.Equal(new TimelineLastCompleted(date, "Call"), row.LastCompleted);
    }

    [Fact]
    public async Task The_last_completed_Connection_is_the_latest_completed_one_and_is_none_for_a_Person_whose_only_Connections_are_attempted()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-100), [scene.Olga], reason: "Elder visit");
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-50), [scene.Olga], reason: "Elder visit", kind: "Card");
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-5), [scene.Olga], reason: "Elder visit", outcome: Outcome.Attempted);
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-5), [scene.Rue], outcome: Outcome.Attempted);

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone);

        Assert.Equal(new TimelineLastCompleted(Today.AddDays(-50), "Card"), RowOf(table, scene.Olga).LastCompleted);
        Assert.Null(RowOf(table, scene.Rue).LastCompleted);
    }

    [Fact]
    public async Task A_removed_Connection_is_not_the_last_completed_Connection()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-100), [scene.Olga], reason: "Elder visit");
        var removed = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-2), [scene.Olga], reason: "Elder visit");
        await RemoveConnectionAsync(scene.Church, removed);

        var row = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone), scene.Olga);

        Assert.Equal(Today.AddDays(-100), row.LastCompleted!.Date);
    }

    [Theory]
    [InlineData(6, "2026-09-01")]
    [InlineData(12, "2026-03-01")]
    [InlineData(18, "2025-09-01")]
    [InlineData(24, "2025-03-01")]
    public async Task The_months_end_with_the_current_month_and_have_the_span_s_count_across_a_year_boundary(int span, string first)
    {
        Clock.SetUtcNow(new DateTimeOffset(2027, 2, 10, 12, 0, 0, TimeSpan.Zero));
        var scene = await SceneAsync();

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone, span);

        Assert.Equal(span, table.Months.Count);
        Assert.Equal(DateOnly.Parse(first), table.Months[0]);
        Assert.Equal(new DateOnly(2027, 2, 1), table.Months[^1]);
        Assert.Equal(new DateOnly(2027, 2, 10), table.Today);
        Assert.Equal(table.Months.Count, table.Months.Distinct().Count());
    }

    [Fact]
    public async Task The_first_day_of_the_first_month_is_in_the_span_and_the_day_before_is_not()
    {
        var scene = await SceneAsync();
        var inside = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", new DateOnly(2026, 1, 1), [scene.Olga], reason: "Elder visit");
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", new DateOnly(2025, 12, 31), [scene.Olga], reason: "Elder visit");

        var row = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone, span: 12), scene.Olga);

        Assert.Equal([inside], row.Marks.Select(m => m.ConnectionId));
    }

    [Fact]
    public async Task Circumstances_overlapping_the_span_are_bands_with_their_dates_and_one_that_ended_before_it_is_not()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Olga, "In hospital", start: Today.AddDays(-100), end: Today.AddDays(-80));
        await AddCircumstanceAsync(scene.Church, scene.Olga, "New baby", start: Today.AddMonths(-20), end: Today.AddMonths(-18));
        await AddCircumstanceAsync(scene.Church, scene.Rue, "Home bound", start: Today.AddMonths(-20));
        await AddCircumstanceAsync(scene.Church, scene.Rue, "New member", start: Today.AddMonths(-14), end: Today.AddMonths(-5));

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone);

        Assert.Equal(
            [("Home bound", Today.AddDays(-60), Today), ("In hospital", Today.AddDays(-100), Today.AddDays(-80))],
            RowOf(table, scene.Olga).Bands.Select(b => (b.Label, b.Start, b.End)).OrderBy(b => b.Label));
        // Began before the span: its real start is kept, so the page can say "since"; ended inside it: it stops where it ended.
        Assert.Equal(
            [("Home bound", Today.AddMonths(-20), Today), ("New member", Today.AddMonths(-14), Today.AddMonths(-5))],
            RowOf(table, scene.Rue).Bands.Select(b => (b.Label, b.Start, b.End)).OrderBy(b => b.Label));
    }

    [Fact]
    public async Task A_Sensitive_Circumstance_is_the_neutral_label_for_a_caller_without_access()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Rue, "Grieving", start: Today.AddDays(-30));
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);

        var admin = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone), scene.Rue);
        var viewer = RowOf(await TableAsync(await AsViewerAsync(scene.Church), TimelineSet.Everyone), scene.Rue);

        Assert.Equal(["Grieving"], admin.Bands.Select(b => b.Label));
        Assert.Equal([LabelledItem.NeutralLabel], viewer.Bands.Select(b => b.Label));
    }

    [Fact]
    public async Task A_Viewer_without_the_Circumstance_field_gets_no_bands_at_all()
    {
        var scene = await SceneAsync();

        var table = await TableAsync(await AsViewerAsync(scene.Church), TimelineSet.Everyone);

        Assert.All(table.Rows, r => Assert.Empty(r.Bands));
    }

    [Fact]
    public async Task Mood_is_flagged_on_a_mark_for_a_Role_that_may_see_it_when_either_face_was_recorded_and_not_for_one_that_may_not()
    {
        var scene = await SceneAsync();
        var both = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-12), [scene.Olga], reason: "Elder visit", arrival: 2, departure: 4);
        var one = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-11), [scene.Olga], reason: "Elder visit", departure: 5);
        var none = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-10), [scene.Olga], reason: "Elder visit");

        var admin = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone), scene.Olga);
        var viewer = RowOf(await TableAsync(await AsViewerAsync(scene.Church), TimelineSet.Everyone), scene.Olga);
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Mood);
        var opened = RowOf(await TableAsync(await AsViewerAsync(scene.Church), TimelineSet.Everyone), scene.Olga);

        Assert.Equal([(both, true), (one, true), (none, false)], admin.Marks.Select(m => (m.ConnectionId, m.MoodRecorded)));
        Assert.All(viewer.Marks, m => Assert.False(m.MoodRecorded));
        Assert.Equal([true, true, false], opened.Marks.Select(m => m.MoodRecorded));
    }

    [Fact]
    public async Task A_Coordinator_who_is_a_Viewer_sees_Mood_and_a_Sensitive_Circumstance_by_name_only_for_Persons_on_their_Teams()
    {
        var scene = await SceneAsync();
        var sam = await scene.Church.AddPersonAsync("Sam", "Brightwater");
        await AddNeedAsync(scene.Church, sam, "We Care Committee");
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);
        foreach (var person in new[] { scene.Olga, scene.Rue, sam })
        {
            await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-12), [person], reason: "Elder visit", arrival: 3, departure: 4);
            await AddCircumstanceAsync(scene.Church, person, "Grieving", start: Today.AddDays(-30));
        }

        var table = await TableAsync(As(scene.Church, scene.QuinLogin), TimelineSet.Everyone);

        // Olga is covered by the Committee's Rule and Sam has an open Need on it: Quin coordinates the Committee.
        foreach (var person in new[] { scene.Olga, sam })
        {
            Assert.True(RowOf(table, person).Marks.Single().MoodRecorded);
            Assert.Contains("Grieving", RowOf(table, person).Bands.Select(b => b.Label));
        }

        Assert.False(RowOf(table, scene.Rue).Marks.Single().MoodRecorded);
        Assert.Equal(["Home bound"], RowOf(table, scene.Olga).Bands.Select(b => b.Label).Where(l => l == "Home bound"));
        Assert.Equal([LabelledItem.NeutralLabel], RowOf(table, scene.Rue).Bands.Select(b => b.Label));
    }

    [Fact]
    public async Task The_Mood_flag_of_a_Connection_is_decided_for_all_its_Visitees_together_so_it_shows_on_every_row_of_the_Connection()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-12), [scene.Olga, scene.Rue], arrival: 3, departure: 4);

        // Olga is on Quin's Team and Rue is not: the Connection is seen through Olga, on Rue's row as well.
        var table = await TableAsync(As(scene.Church, scene.QuinLogin), TimelineSet.Everyone);

        Assert.True(RowOf(table, scene.Olga).Marks.Single().MoodRecorded);
        Assert.True(RowOf(table, scene.Rue).Marks.Single().MoodRecorded);
    }

    [Fact]
    public async Task With_the_Team_Coordinator_column_closed_for_Mood_a_Coordinator_gets_no_Mood_flag_on_any_row()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-12), [scene.Olga], reason: "Elder visit", arrival: 3, departure: 4);
        await CloseCoordinatorColumnAsync(scene.Church, BuiltInField.Mood);

        var table = await TableAsync(As(scene.Church, scene.QuinLogin), TimelineSet.Everyone);

        Assert.All(table.Rows, r => Assert.All(r.Marks, m => Assert.False(m.MoodRecorded)));
    }

    [Fact]
    public async Task A_mark_for_a_Kind_the_church_has_added_carries_the_picture_and_color_chosen_for_it()
    {
        var scene = await SceneAsync();
        await AddKindAsync(scene.Church, "Meal", KindPicture.Envelope, KindColor.Rust);
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-12), [scene.Olga], reason: "Elder visit", kind: "Meal");

        var mark = RowOf(await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone), scene.Olga).Marks.Single();

        Assert.Equal(("Meal", KindPicture.Envelope, KindColor.Rust), (mark.KindName, mark.KindPicture, mark.KindColor));
    }

    [Fact]
    public async Task Another_churchs_Connections_never_appear_on_a_row()
    {
        var scene = await SceneAsync();
        var other = await NewChurchAsync("Another Invented Church");
        var stranger = await other.AddPersonAsync("Zed", "Zimmer");
        var team = await other.TeamIdAsync("Elders");
        await other.AddConnectionAsync(stranger, team, Today.AddDays(-2), stranger);

        var table = await TableAsync(AsAdmin(scene.Church), TimelineSet.Everyone);

        Assert.All(table.Rows, r => Assert.Empty(r.Marks));
        Assert.DoesNotContain("Zed Zimmer", table.Rows.Select(r => r.FullName));
    }
}
