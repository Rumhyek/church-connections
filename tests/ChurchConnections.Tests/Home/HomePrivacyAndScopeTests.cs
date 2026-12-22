using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.Home;

/// <summary>What Home discloses: no more than any other page, and never another church's rows.</summary>
public class HomePrivacyAndScopeTests : HomeTest
{
    [Fact]
    public async Task A_Sensitive_Reason_or_Circumstance_comes_back_as_its_neutral_label_for_a_user_without_access_and_in_full_for_an_Admin()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben);
        var person = await church.AddPersonAsync("Dina", "Overdale", status: "Regular attender");
        var need = await AddNeedAsync(church, person, team, "Asked for a visit", reason: "Bereavement");
        await AssignAsync(church, ben, needId: need);
        await AddReviewCircumstanceAsync(church, person, "Grieving", reviewInDays: 2);
        var cy = await church.AddPersonAsync("Cy", "Elsewhere", status: "Inactive");
        await church.AddTeamAsync("Test Other", TeamType.Committee, cy);
        var viewer = await LoginForAsync(church, ben);

        var hidden = await HomeAsync(church, viewer);
        await OpenFieldToViewerAsync(church, BuiltInField.Reason);
        await OpenFieldToViewerAsync(church, BuiltInField.Circumstance);
        var neutral = await HomeAsync(church, viewer);
        var admin = await HomeAsAdminAsync(church);

        // A Sensitive Need whose Reason field is hidden still leaves only the neutral label, and no text.
        Assert.True(hidden.ToSee!.Needs.Rows.Single().NeedReason!.IsReplacement);
        Assert.Null(hidden.ToSee.Needs.Rows.Single().NeedText);
        var reason = neutral.ToSee!.Needs.Rows.Single().NeedReason!;
        Assert.True(reason.IsReplacement);
        Assert.NotEqual("Bereavement", reason.Label);
        Assert.Null(reason.Id);
        Assert.True(neutral.ToDecide is null);

        // Cy coordinates a Team the Person is not on, so the Team Coordinator column does not lift the label.
        var coordinator = await HomeAsync(church, await LoginForAsync(church, cy));
        var review = Assert.Single(coordinator.ToDecide!.Review);
        Assert.True(review.Circumstance!.IsReplacement);
        Assert.NotEqual("Grieving", review.Circumstance.Label);
        Assert.Equal("Grieving", Assert.Single(admin.ToDecide!.Review).Circumstance!.Label);
    }

    [Fact]
    public async Task A_Needs_text_is_withheld_with_its_neutral_label_when_its_Reason_is_Sensitive_and_the_user_has_no_access_to_it()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben);
        var person = await church.AddPersonAsync("Dina", "Overdale", status: "Regular attender");
        var need = await AddNeedAsync(church, person, team, "Lost her husband last week", reason: "Bereavement");
        var plain = await AddNeedAsync(church, person, team, "Needs a lift", reason: "Need");
        await AssignAsync(church, ben, needId: need);
        await AssignAsync(church, ben, needId: plain);
        await OpenFieldToViewerAsync(church, BuiltInField.Reason);
        var viewer = await LoginForAsync(church, ben);

        var rows = (await HomeAsync(church, viewer)).ToSee!.Needs.Rows;

        Assert.Null(rows.Single(r => r.NeedId == need).NeedText);
        Assert.True(rows.Single(r => r.NeedId == need).NeedReason!.IsReplacement);
        Assert.Equal("Needs a lift", rows.Single(r => r.NeedId == plain).NeedText);
    }

    [Fact]
    public async Task A_Circumstance_up_for_review_is_left_out_when_the_user_may_not_see_Circumstances()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var person = await church.AddPersonAsync("Dina", "Overdale", status: "Regular attender");
        await AddReviewCircumstanceAsync(church, person, "In hospital", reviewInDays: 2);
        var cy = await church.AddPersonAsync("Cy", "Elsewhere", status: "Inactive");
        await church.AddTeamAsync("Test Other", TeamType.Committee, cy);
        var coordinator = await LoginForAsync(church, cy);

        var hidden = (await HomeAsync(church, coordinator)).ToDecide!;
        await OpenFieldToViewerAsync(church, BuiltInField.Circumstance);
        var shown = (await HomeAsync(church, coordinator)).ToDecide!;

        Assert.Empty(hidden.Review);
        Assert.Equal("In hospital", Assert.Single(shown.Review).Circumstance!.Label);
    }

    [Fact]
    public async Task Another_churchs_rows_never_appear()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var other = await NewChurchAsync();
        var zed = await other.AddPersonAsync("Zed", "Otherchurch", status: "Child");
        var otherTeam = await other.AddTeamAsync("Elsewhere Committee", TeamType.Committee, zed);
        await AddNeedAsync(other, zed, otherTeam, "Not ours");
        await AddReviewCircumstanceAsync(other, zed, "In hospital", reviewInDays: 1);

        var home = await HomeAsAdminAsync(church);

        Assert.DoesNotContain(home.ToDecide!.Teams, t => t.Team.Name == "Elsewhere Committee");
        Assert.DoesNotContain(home.ToDecide.Uncovered, u => u.PersonName.Contains("Otherchurch"));
        Assert.DoesNotContain(home.ToDecide.Review, r => r.PersonName.Contains("Otherchurch"));
        Assert.All(home.ToDecide.Teams, t => Assert.DoesNotContain(t.Rows, r => r.Name.Contains("Otherchurch")));
    }

    [Fact]
    public async Task Nobody_signed_in_is_refused()
    {
        var church = await NewChurchAsync();

        await Assert.ThrowsAsync<NotPermittedException>(() => HomeAsync(church, 0));
    }
}
