using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Timelines;

/// <summary>One Connection in full for the detail view: what privacy lets through, and who may correct it.</summary>
public class GetConnectionTests : TimelinesTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Rue, int Quin, int Pia, int RueLogin, int QuinLogin);

    // Rue is a Caregiver on the Elders; Quin coordinates the We Care Committee, whose home bound list holds Olga.
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        var pia = await church.AddPersonAsync("Pia", "Pellworth");
        await AddCaregiverAsync(church, "Elders", rue);
        await AddCaregiverAsync(church, "We Care Committee", quin, coordinator: true);
        await AddCircumstanceAsync(church, olga, "Home bound", start: Today.AddDays(-60));
        return new Scene(church, olga, rue, quin, pia,
            await AddLoginAsync(church, "rue@example.org", personId: rue), await AddLoginAsync(church, "quin@example.org", personId: quin));
    }

    private static Task<ConnectionCard?> CardAsync(IServiceProvider scope, int connectionId) =>
        scope.GetRequiredService<IGetConnectionService>().GetAsync(connectionId);

    [Fact]
    public async Task An_Admin_gets_every_field()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == scene.Church.Id)).NotesEnabled = true;
            await context.SaveChangesAsync();
        }

        var id = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga, scene.Pia], reason: "Bereavement",
            arrival: 2, departure: 4, kind: "Call", note: "Brought soup.", enteredByCaregiver: false);

        var card = (await CardAsync(AsAdmin(scene.Church), id))!;

        Assert.Equal((id, Today.AddDays(-3), "Call", KindPicture.Phone, KindColor.Blue, Outcome.Completed), (card.ConnectionId, card.Date, card.KindName, card.KindPicture, card.KindColor, card.Outcome));
        Assert.Equal(["Olga Ashdown", "Pia Pellworth"], card.Visitees.Select(v => v.FullName));
        Assert.Equal(("Rue Dunmere", "Elders"), (card.CaregiverName, card.TeamName));
        Assert.Equal("Bereavement", card.Reason!.Label);
        Assert.Equal(new ConnectionCardFace(2, "Low"), card.Arrival);
        Assert.Equal(new ConnectionCardFace(4, "Content"), card.Departure);
        Assert.True(card.MoodSecondhand);
        Assert.Equal("Brought soup.", card.Note);
        Assert.True(card.MayCorrect);
    }

    [Fact]
    public async Task Mood_is_absent_for_a_Role_that_may_not_see_it_one_face_is_returned_when_only_one_was_recorded_and_secondhand_is_reported()
    {
        var scene = await SceneAsync();
        var one = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga], arrival: 5);
        var firsthand = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-2), [scene.Olga], arrival: 3, departure: 3);

        var admin = AsAdmin(scene.Church);
        var viewer = await AsViewerAsync(scene.Church);

        var onlyOne = (await CardAsync(admin, one))!;
        Assert.Equal((new ConnectionCardFace(5, "Joyful"), null), (onlyOne.Arrival, onlyOne.Departure));
        Assert.False(onlyOne.MoodSecondhand);
        Assert.False((await CardAsync(admin, firsthand))!.MoodSecondhand);

        var hidden = (await CardAsync(viewer, one))!;
        Assert.Equal((null, null, false), (hidden.Arrival, hidden.Departure, hidden.MoodSecondhand));
    }

    [Fact]
    public async Task A_Sensitive_Reason_is_its_neutral_label_for_a_user_without_access_and_the_Reason_is_absent_when_the_field_is_hidden()
    {
        var scene = await SceneAsync();
        var id = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga], reason: "Bereavement");

        var hiddenReason = (await CardAsync(await AsViewerAsync(scene.Church), id))!;
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Reason);
        var neutral = (await CardAsync(await AsViewerAsync(scene.Church), id))!;

        Assert.Null(hiddenReason.Reason);
        Assert.Equal(LabelledItem.NeutralLabel, neutral.Reason!.Label);
        Assert.True(neutral.Reason.IsReplacement);
    }

    [Fact]
    public async Task A_Coordinator_who_is_a_Viewer_sees_Mood_and_a_Sensitive_Reason_by_name_for_a_Connection_with_a_Person_on_their_Teams_and_neither_otherwise()
    {
        var scene = await SceneAsync();
        var onTeam = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga], reason: "Bereavement", arrival: 2, departure: 3);
        var offTeam = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Pia], reason: "Bereavement", arrival: 2, departure: 3);
        // One Connection, one record of one visit: it is shown when any Visitee is on a Team the caller coordinates.
        var mixed = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Pia, scene.Olga], reason: "Bereavement", arrival: 2, departure: 3);
        var scope = As(scene.Church, scene.QuinLogin);

        var seen = (await CardAsync(scope, onTeam))!;
        var unseen = (await CardAsync(scope, offTeam))!;
        var mixedCard = (await CardAsync(scope, mixed))!;

        Assert.Equal(("Bereavement", new ConnectionCardFace(2, "Low")), (seen.Reason!.Label, seen.Arrival));
        Assert.Equal((null, null), (unseen.Reason, unseen.Arrival));
        Assert.Equal(("Bereavement", new ConnectionCardFace(2, "Low")), (mixedCard.Reason!.Label, mixedCard.Arrival));
    }

    [Fact]
    public async Task The_Team_returned_is_the_Team_recorded_on_the_Connection_and_not_one_the_Caregiver_is_on()
    {
        var scene = await SceneAsync();
        await AddCaregiverAsync(scene.Church, "We Care Committee", scene.Rue);
        var id = await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", Today.AddDays(-3), [scene.Olga]);

        Assert.Equal("We Care Committee", (await CardAsync(AsAdmin(scene.Church), id))!.TeamName);
    }

    [Fact]
    public async Task The_Note_is_absent_when_Notes_are_off_and_when_the_caller_may_not_see_it()
    {
        var scene = await SceneAsync();
        var id = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga], note: "Brought soup.");

        Assert.Null((await CardAsync(AsAdmin(scene.Church), id))!.Note);

        await using (var context = scene.Church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == scene.Church.Id)).NotesEnabled = true;
            await context.SaveChangesAsync();
        }

        Assert.Equal("Brought soup.", (await CardAsync(AsAdmin(scene.Church), id))!.Note);
        Assert.Null((await CardAsync(await AsViewerAsync(scene.Church), id))!.Note);
    }

    [Fact]
    public async Task A_Connection_may_be_corrected_by_an_Admin_the_Coordinator_of_the_Team_recorded_on_it_and_its_own_Caregiver_and_by_no_one_else()
    {
        var scene = await SceneAsync();
        await AddCaregiverAsync(scene.Church, "We Care Committee", scene.Rue);
        var forElders = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga]);
        var forCommittee = await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", Today.AddDays(-3), [scene.Olga]);
        var plainViewer = await AsViewerAsync(scene.Church, scene.Pia);

        async Task<bool> MayAsync(IServiceProvider scope, int id) => (await CardAsync(scope, id))!.MayCorrect;

        Assert.True(await MayAsync(AsAdmin(scene.Church), forElders));
        Assert.True(await MayAsync(As(scene.Church, scene.QuinLogin), forCommittee));
        Assert.True(await MayAsync(As(scene.Church, scene.RueLogin), forElders));
        Assert.True(await MayAsync(As(scene.Church, scene.RueLogin), forCommittee));
        // Quin coordinates the Committee, which the Caregiver is also on, but the Connection was made for the Elders.
        Assert.False(await MayAsync(As(scene.Church, scene.QuinLogin), forElders));
        Assert.False(await MayAsync(plainViewer, forElders));
        Assert.False(await MayAsync(plainViewer, forCommittee));
    }

    [Fact]
    public async Task A_removed_Connection_a_missing_one_and_another_churchs_are_not_found()
    {
        var scene = await SceneAsync();
        var removed = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga]);
        await RemoveConnectionAsync(scene.Church, removed);
        var other = await NewChurchAsync("Another Invented Church");
        var stranger = await other.AddPersonAsync("Zed", "Zimmer");
        var elsewhere = await other.AddConnectionAsync(stranger, await other.TeamIdAsync("Elders"), Today.AddDays(-2), stranger);
        var admin = AsAdmin(scene.Church);

        Assert.Null(await CardAsync(admin, removed));
        Assert.Null(await CardAsync(admin, 999_999));
        Assert.Null(await CardAsync(admin, elsewhere));
    }

    [Fact]
    public async Task Reading_a_Connection_needs_a_current_Login()
    {
        var scene = await SceneAsync();
        var id = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-3), [scene.Olga]);

        await Assert.ThrowsAsync<NotPermittedException>(() => CardAsync(As(scene.Church, null), id));
    }
}
