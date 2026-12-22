using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.PersonPage;

/// <summary>Open Needs as the Person page reads them, and "up for review" as the Fine tuning lead time decides it.</summary>
public class GetPersonNeedsAndReviewTests : PersonPageTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Rue, int NeedId);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        await AddCaregiverAsync(church, "We Care Committee", rue, coordinator: true);
        var need = await AddNeedAsync(church, olga, "We Care Committee", "Hospital", "Bring the post");
        return new Scene(church, olga, rue, need);
    }

    private async Task<int> OpenNeedCountAsync(Scene scene) => (await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds.Count;

    private async Task ChangeConnectionAsync(Scene scene, int connectionId, Action<Domain.LogConnection.Connection> change)
    {
        await using var context = scene.Church.Context();
        var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);
        change(connection);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task An_open_Need_carries_its_text_Reason_Team_date_raised_and_who_is_going()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            context.Assignments.Add(new Domain.CareList.Assignment { CaregiverId = scene.Rue, NeedId = scene.NeedId, MadeOn = Today, MadeByLoginId = scene.Church.AdminLoginId });
            await context.SaveChangesAsync();
        }

        var need = Assert.Single((await PageAsync(AsAdmin(scene.Church), scene.Olga)).OpenNeeds);

        Assert.Equal("Bring the post", need.Text);
        Assert.Equal("Hospital", need.Reason!.Label);
        Assert.Equal("We Care Committee", need.TeamName);
        Assert.Equal(Today, need.RaisedOn);
        Assert.Equal("Rue Dunmere", need.Going!.Name);
    }

    [Fact]
    public async Task A_Need_is_still_open_after_an_attempted_or_a_declined_Connection_is_logged_from_it_and_gone_after_a_completed_one()
    {
        var scene = await SceneAsync();

        await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", Today, [scene.Olga], reason: "Hospital", outcome: Outcome.Attempted, needId: scene.NeedId);
        await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", Today, [scene.Olga], reason: "Hospital", outcome: Outcome.Declined, needId: scene.NeedId);
        Assert.Equal(1, await OpenNeedCountAsync(scene));

        await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", Today, [scene.Olga], reason: "Hospital", needId: scene.NeedId);
        Assert.Equal(0, await OpenNeedCountAsync(scene));
    }

    [Fact]
    public async Task A_Need_is_back_after_the_completed_Connection_that_closed_it_is_changed_to_attempted_or_declined_or_removed()
    {
        var scene = await SceneAsync();
        var connection = await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", Today, [scene.Olga], reason: "Hospital", needId: scene.NeedId);
        Assert.Equal(0, await OpenNeedCountAsync(scene));

        await ChangeConnectionAsync(scene, connection, c => c.Outcome = Outcome.Attempted);
        Assert.Equal(1, await OpenNeedCountAsync(scene));

        await ChangeConnectionAsync(scene, connection, c => c.Outcome = Outcome.Completed);
        Assert.Equal(0, await OpenNeedCountAsync(scene));

        await ChangeConnectionAsync(scene, connection, c => c.Outcome = Outcome.Declined);
        Assert.Equal(1, await OpenNeedCountAsync(scene));

        await ChangeConnectionAsync(scene, connection, c => c.Outcome = Outcome.Completed);
        await ChangeConnectionAsync(scene, connection, c => c.IsDeleted = true);
        Assert.Equal(1, await OpenNeedCountAsync(scene));
    }

    [Fact]
    public async Task A_temporary_Circumstance_is_up_for_review_from_the_Fine_tuning_lead_time_before_its_review_date_and_changing_the_lead_changes_the_answer()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Olga, "In hospital", review: Today.AddDays(10));
        await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound");

        var early = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances;
        Assert.False(early.Single(c => c.Name == "In hospital").UpForReview);

        await using (var context = scene.Church.Context())
        {
            var church = await context.Churches.SingleAsync(c => c.Id == scene.Church.Id);
            church.FineTuning = church.FineTuning with { CircumstanceReviewLeadDays = 10 };
            await context.SaveChangesAsync();
        }

        var later = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Circumstances;
        Assert.True(later.Single(c => c.Name == "In hospital").UpForReview);
        Assert.False(later.Single(c => c.Name == "Home bound").UpForReview);
        Assert.Equal(14, later.Single(c => c.Name == "In hospital").ExtendDays);
        Assert.Equal(Today, later.Single(c => c.Name == "In hospital").Began);
    }
}
