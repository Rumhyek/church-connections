using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.CareSheet;

/// <summary>
/// What the Care sheet withholds. The sheet is made to be left on a table, so a Sensitive Reason or Circumstance prints as
/// its neutral label for everyone, and a field not marked for print is absent whoever asks.
/// </summary>
public class CareSheetPrivacyTests : CareSheetTest
{
    private const string Label = "care need";

    private sealed record Callers(int Admin, int Coordinator, int Viewer);

    private static string? WhyOf(PrintedCareSheets sheets, string name) =>
        sheets.Sheets.SelectMany(s => s.Groups).SelectMany(g => g.Entries).Single(e => e.Name == name).Why;

    /// <summary>
    /// Opens Reason, Circumstance and Sensitive items to the Viewer Role and marks Sensitive items printable, so that every
    /// route that could show a Sensitive item in full is open. The sheet must still print the label.
    /// </summary>
    private async Task<Callers> EveryRouteOpenAsync(CommitteeScene scene)
    {
        foreach (var field in new[] { BuiltInField.Reason, BuiltInField.Circumstance, BuiltInField.SensitiveItems })
        {
            await OpenFieldToViewerAsync(scene.Church, field);
        }

        await SetMayPrintAsync(scene.Church, BuiltInField.SensitiveItems, true);
        return new Callers(scene.Church.AdminLoginId, scene.CoordinatorLogin, scene.ViewerLogin);
    }

    [Fact]
    public async Task A_Need_prints_its_text_unless_its_Reason_is_Sensitive_and_then_only_the_neutral_label_for_an_Admin_the_Coordinator_and_a_Viewer_alike()
    {
        var scene = await CommitteeSceneAsync();
        var ordinary = await scene.Church.AddPersonAsync("Odo", "Ordinary", status: "Inactive");
        var private_ = await scene.Church.AddPersonAsync("Pru", "Private", status: "Inactive");
        await AddReasonAsync(scene.Church, "Quiet matter", sensitive: true);
        await AddNeedAsync(scene.Church, ordinary, scene.Team, "Needs a lift to church");
        await AddNeedAsync(scene.Church, private_, scene.Team, "Wants a quiet word", reason: "Quiet matter");
        var callers = await EveryRouteOpenAsync(scene);

        foreach (var login in new[] { callers.Admin, callers.Coordinator, callers.Viewer })
        {
            var sheets = await GetAsync(scene.Church, login, scene.Team);

            Assert.Equal("Needs a lift to church", WhyOf(sheets, "Odo Ordinary"));
            Assert.Equal(Label, WhyOf(sheets, "Pru Private"));
        }
    }

    [Fact]
    public async Task A_Rule_with_a_Sensitive_Reason_prints_the_neutral_label_as_its_Why_for_everyone()
    {
        var scene = await CommitteeSceneAsync();
        var quiet = await AddReasonAsync(scene.Church, "Quiet matter", sensitive: true);
        var sensitiveRule = await AddRuleAsync(scene.Church, "Quiet check-in", scene.Team);
        await AcceptReasonAsync(scene.Church, sensitiveRule, quiet);
        await scene.Church.AddPersonAsync("Odo", "Covered");
        var callers = await EveryRouteOpenAsync(scene);

        foreach (var login in new[] { callers.Admin, callers.Coordinator, callers.Viewer })
        {
            Assert.Equal(Label, WhyOf(await GetAsync(scene.Church, login, scene.Team), "Odo Covered"));
        }
    }

    [Fact]
    public async Task A_Rule_covering_a_Sensitive_Circumstance_prints_the_neutral_label_as_its_Why_for_everyone()
    {
        var scene = await CommitteeSceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Grief support", scene.Team);
        await CoverCircumstanceTypeAsync(scene.Church, rule, "Grieving");
        var person = await scene.Church.AddPersonAsync("Odo", "Mournley");
        await AddCircumstanceAsync(scene.Church, person, "Grieving");
        var callers = await EveryRouteOpenAsync(scene);

        foreach (var login in new[] { callers.Admin, callers.Coordinator, callers.Viewer })
        {
            Assert.Equal(Label, WhyOf(await GetAsync(scene.Church, login, scene.Team), "Odo Mournley"));
        }
    }

    [Fact]
    public async Task A_Rule_with_nothing_Sensitive_behind_it_prints_its_name_and_no_private_name_appears_anywhere_in_the_result()
    {
        var scene = await CommitteeSceneAsync();
        var quiet = await AddReasonAsync(scene.Church, "Quiet matter", sensitive: true);
        var sensitiveRule = await AddRuleAsync(scene.Church, "Quiet check-in", scene.Team);
        await AcceptReasonAsync(scene.Church, sensitiveRule, quiet);
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, coveredStatus: "Regular attender");
        await scene.Church.AddPersonAsync("Odo", "Covered");
        await scene.Church.AddPersonAsync("Rae", "Plain", status: "Regular attender");
        await EveryRouteOpenAsync(scene);

        var sheets = await GetAsAdminAsync(scene.Church, scene.Team);

        Assert.Equal("Monthly visit", WhyOf(sheets, "Rae Plain"));
        Assert.DoesNotContain("Quiet", System.Text.Json.JsonSerializer.Serialize(sheets));
    }

    [Fact]
    public async Task A_field_not_marked_for_print_is_withheld_even_from_a_Role_that_sees_it_on_screen()
    {
        var scene = await CommitteeSceneAsync();
        var person = await scene.Church.AddPersonAsync("Pru", "Private", status: "Inactive");
        await AddReasonAsync(scene.Church, "Quiet matter", sensitive: true);
        await AddNeedAsync(scene.Church, person, scene.Team, "Wants a quiet word", reason: "Quiet matter");
        var callers = await EveryRouteOpenAsync(scene);

        foreach (var login in new[] { callers.Admin, callers.Coordinator, callers.Viewer })
        {
            Assert.Equal(Label, WhyOf(await GetAsync(scene.Church, login, scene.Team), "Pru Private"));
        }

        await SetMayPrintAsync(scene.Church, BuiltInField.Reason, false);

        foreach (var login in new[] { callers.Admin, callers.Coordinator, callers.Viewer })
        {
            var entry = (await GetAsync(scene.Church, login, scene.Team)).Sheets.Single().Groups.Single().Entries.Single();
            Assert.Null(entry.Why);
            Assert.DoesNotContain("quiet", System.Text.Json.JsonSerializer.Serialize(entry), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task A_Sensitive_item_the_Role_may_not_see_is_withheld_not_replaced_by_a_hint_that_something_is_there()
    {
        var scene = await CommitteeSceneAsync();
        var person = await scene.Church.AddPersonAsync("Pru", "Private", status: "Inactive");
        await AddReasonAsync(scene.Church, "Quiet matter", sensitive: true);
        await AddNeedAsync(scene.Church, person, scene.Team, "Wants a quiet word", reason: "Quiet matter");
        var otherCoordinator = await AddLoginAsync(scene.Church, "outside@example.org", personId: await scene.Church.AddPersonAsync("Zed", "Outside", status: "Inactive"));

        // The Viewer Role is not given the Reason field, and this caller coordinates no Team the Person is on.
        var entry = (await GetAsync(scene.Church, otherCoordinator, scene.Team)).Sheets.Single().Groups.Single().Entries.Single();

        Assert.Null(entry.Why);
    }
}
