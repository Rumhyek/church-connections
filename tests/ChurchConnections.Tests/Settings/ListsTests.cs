using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>The Lists section's Services: reading the four lists, renaming, adding, removing and the flags.</summary>
public class ListsTests : SettingsSectionsTest
{
    private static Task<ListsOverview> ListsAsync(IServiceProvider scope) => scope.GetRequiredService<IGetListsService>().GetAsync();

    private static ReasonDraft ReasonOf(ReasonWord w) => new(w.Id, w.Name, w.IsSensitive);

    private static KindDraft KindOf(KindWord w) => new(w.Id, w.Name, null, null);

    private static MembershipStatusDraft StatusOf(MembershipStatusWord w) => new(w.Id, w.Name, w.CountsAsActive);

    private static CircumstanceTypeDraft TypeOf(CircumstanceTypeWord w) => new(w.Id, w.Name, w.IsTemporary, w.DefaultReviewDays, w.IsSensitive);

    private async Task<(TestChurch Church, int Ada, int Fay)> ChurchWithAConnectionAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield");
        var fay = await church.AddPersonAsync("Fay", "Visitee");
        var team = await church.TeamIdAsync("We Care Committee");
        await church.AddConnectionAsync(ada, team, new DateOnly(2026, 12, 1), fay);
        await church.AddConnectionAsync(ada, team, new DateOnly(2026, 12, 8), fay);
        return (church, ada, fay);
    }

    [Fact]
    public async Task The_four_lists_come_back_with_their_flags_and_what_uses_each_word()
    {
        var (church, _, _) = await ChurchWithAConnectionAsync();

        var lists = await ListsAsync(CallAsAdmin(church));

        var visit = lists.Kinds.Single(k => k.Name == "Visit");
        Assert.Equal((KindPicture.House, KindColor.Indigo, 4, 2, false), (visit.Picture, visit.Color, visit.RuleCount, visit.ConnectionCount, visit.CanRemove));
        var weCare = lists.Reasons.Single(r => r.Name == "We Care");
        Assert.Equal((1, 2, false), (weCare.RuleCount, weCare.ConnectionCount, weCare.CanRemove));
        Assert.True(lists.Reasons.Single(r => r.Name == "Bereavement").IsSensitive);
        Assert.True(lists.Reasons.Single(r => r.Name == "Communion").CanRemove);
        Assert.True(lists.MembershipStatuses.Single(s => s.Name == "Member").CountsAsActive);
        Assert.False(lists.MembershipStatuses.Single(s => s.Name == "Inactive").CountsAsActive);
        Assert.Equal(2, lists.MembershipStatuses.Single(s => s.Name == "Member").PersonCount);
        Assert.True(lists.MembershipStatuses.Single(s => s.Name == "Deceased").CanRemove);
        var homeBound = lists.CircumstanceTypes.Single(t => t.Name == "Home bound");
        Assert.Equal((false, (int?)null, false), (homeBound.IsTemporary, homeBound.DefaultReviewDays, homeBound.IsSensitive));
        var grieving = lists.CircumstanceTypes.Single(t => t.Name == "Grieving");
        Assert.Equal((true, (int?)60, true), (grieving.IsTemporary, grieving.DefaultReviewDays, grieving.IsSensitive));
        Assert.Equal(["Visit", "Call", "Card", "Message"], lists.Kinds.Select(k => k.Name).ToArray());
    }

    [Fact]
    public async Task The_rename_preview_counts_what_the_word_touches_is_zero_for_an_unused_word_and_reports_a_taken_name()
    {
        var (church, _, _) = await ChurchWithAConnectionAsync();
        var admin = CallAsAdmin(church);
        var preview = admin.GetRequiredService<IPreviewListRenameService>();
        var weCare = await church.ReasonIdAsync("We Care");
        var communion = await church.ReasonIdAsync("Communion");

        var used = await preview.PreviewAsync(ConfiguredList.Reasons, weCare, "Care visit");
        var unused = await preview.PreviewAsync(ConfiguredList.Reasons, communion, "Lord's Supper");
        var taken = await preview.PreviewAsync(ConfiguredList.Reasons, communion, "we care");

        Assert.Equal((1, 2, false), (used.RuleCount, used.OtherCount, used.NameIsTaken));
        Assert.Equal("This renames it on 2 Connections and 1 Rule.", used.Sentence);
        Assert.Equal((0, 0, false), (unused.RuleCount, unused.OtherCount, unused.NameIsTaken));
        Assert.Contains("Nothing uses it yet", unused.Sentence);
        Assert.True(taken.NameIsTaken);
    }

    [Fact]
    public async Task The_rename_preview_counts_Persons_for_a_Membership_status_and_Circumstance_type()
    {
        var small = await SmallChurchAsync();
        var admin = CallAsAdmin(small.Church);
        var preview = admin.GetRequiredService<IPreviewListRenameService>();

        var status = await preview.PreviewAsync(ConfiguredList.MembershipStatuses, await small.Church.MembershipStatusIdAsync("Regular attender"), "Attender");
        var circumstance = await preview.PreviewAsync(ConfiguredList.CircumstanceTypes, await small.Church.CircumstanceTypeIdAsync("Home bound"), "Housebound");
        var kind = await preview.PreviewAsync(ConfiguredList.Kinds, await small.Church.KindIdAsync("Card"), "Card sent");

        Assert.Equal((3, 3), (status.RuleCount, status.OtherCount));
        Assert.Contains("3 Persons", status.Sentence);
        Assert.Equal((1, 2), (circumstance.RuleCount, circumstance.OtherCount));
        Assert.Equal((0, 0), (kind.RuleCount, kind.OtherCount));
    }

    [Fact]
    public async Task A_renamed_word_in_use_shows_the_new_name_on_old_Connections_and_in_a_Rules_sentence()
    {
        var (church, ada, fay) = await ChurchWithAConnectionAsync();
        var admin = CallAsAdmin(church);
        var kinds = (await ListsAsync(admin)).Kinds;

        var result = await admin.GetRequiredService<ISaveKindsService>().SaveAsync(kinds.Select(k => KindOf(k) with { Name = k.Name == "Visit" ? "Home visit" : k.Name }).ToList());

        Assert.True(result.IsSaved);
        var timeline = await admin.GetRequiredService<IGetPersonTimelineService>().GetAsync(fay);
        Assert.All(timeline!.Marks, m => Assert.Equal("Home visit", m.KindName));
        var rules = await admin.GetRequiredService<IGetRulesService>().GetAsync();
        Assert.Contains(rules.Teams.SelectMany(t => t.Rules), r => r.Sentence.Text.Contains("home visit", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(4, (await ListsAsync(admin)).Kinds.Count);
        Assert.True(ada > 0);
    }

    [Fact]
    public async Task A_renamed_Membership_status_keeps_its_Persons_and_Rules()
    {
        var small = await SmallChurchAsync();
        var admin = CallAsAdmin(small.Church);
        var before = (await ListsAsync(admin)).MembershipStatuses;

        var result = await admin.GetRequiredService<ISaveMembershipStatusesService>().SaveAsync(
            before.Select(s => StatusOf(s) with { Name = s.Name == "Regular attender" ? "Attender" : s.Name }).ToList());

        Assert.True(result.IsSaved);
        var renamed = (await ListsAsync(admin)).MembershipStatuses.Single(s => s.Id == before.Single(b => b.Name == "Regular attender").Id);
        Assert.Equal(("Attender", 3, 3), (renamed.Name, renamed.PersonCount, renamed.RuleCount));
    }

    [Fact]
    public async Task An_unused_word_is_removed_and_no_longer_offered_and_a_word_in_use_is_refused_even_when_asked_for()
    {
        var (church, _, _) = await ChurchWithAConnectionAsync();
        var admin = CallAsAdmin(church);
        var reasons = (await ListsAsync(admin)).Reasons;
        var save = admin.GetRequiredService<ISaveReasonsService>();

        var removeUnused = await save.SaveAsync(reasons.Where(r => r.Name != "Communion").Select(ReasonOf).ToList());
        var removeUsedByConnections = await save.SaveAsync((await ListsAsync(admin)).Reasons.Where(r => r.Name != "We Care").Select(ReasonOf).ToList());
        var removeUsedByRule = await save.SaveAsync((await ListsAsync(admin)).Reasons.Where(r => r.Name != "Elder visit").Select(ReasonOf).ToList());

        Assert.True(removeUnused.IsSaved);
        Assert.False(removeUsedByConnections.IsSaved);
        Assert.False(removeUsedByRule.IsSaved);
        var after = (await ListsAsync(admin)).Reasons;
        Assert.DoesNotContain(after, r => r.Name == "Communion");
        Assert.Contains(after, r => r.Name == "We Care");
        Assert.Contains(after, r => r.Name == "Elder visit");
        var choices = await admin.GetRequiredService<IGetRuleChoicesService>().GetAsync();
        Assert.DoesNotContain(choices.Reasons, r => r.Name == "Communion");
    }

    [Fact]
    public async Task A_Membership_status_or_Circumstance_type_used_by_a_Person_is_refused_removal()
    {
        var small = await SmallChurchAsync();
        var admin = CallAsAdmin(small.Church);
        var lists = await ListsAsync(admin);

        // Deceased is used by nobody; Child has Dov and Gus. In this church no Rule covers Child.
        var removeChild = await admin.GetRequiredService<ISaveMembershipStatusesService>().SaveAsync(lists.MembershipStatuses.Where(s => s.Name != "Child").Select(StatusOf).ToList());
        var removeDeceased = await admin.GetRequiredService<ISaveMembershipStatusesService>().SaveAsync(lists.MembershipStatuses.Where(s => s.Name != "Deceased").Select(StatusOf).ToList());
        await AddCircumstanceAsync(small.Church, small.Alma, "Grieving");
        var removeGrieving = await admin.GetRequiredService<ISaveCircumstanceTypesService>().SaveAsync(lists.CircumstanceTypes.Where(t => t.Name != "Grieving").Select(TypeOf).ToList());
        var removeSurgery = await admin.GetRequiredService<ISaveCircumstanceTypesService>().SaveAsync(lists.CircumstanceTypes.Where(t => t.Name != "Recovering from surgery").Select(TypeOf).ToList());

        Assert.False(removeChild.IsSaved);
        Assert.True(removeDeceased.IsSaved);
        Assert.False(removeGrieving.IsSaved);
        Assert.True(removeSurgery.IsSaved);
    }

    [Fact]
    public async Task An_empty_name_and_a_name_already_on_the_list_in_any_case_are_refused_and_a_rejected_save_changes_nothing()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var reasons = (await ListsAsync(admin)).Reasons.Select(ReasonOf).ToList();
        var save = admin.GetRequiredService<ISaveReasonsService>();

        var empty = await save.SaveAsync([.. reasons, new ReasonDraft(null, "  ", false)]);
        var duplicate = await save.SaveAsync([.. reasons, new ReasonDraft(null, "HOSPITAL", false)]);
        var renamedOntoAnother = await save.SaveAsync(reasons.Select(r => r.Name == "Communion" ? r with { Name = "we care" } : r).ToList());
        var good = await save.SaveAsync([.. reasons, new ReasonDraft(null, "Birthday", true)]);

        Assert.False(empty.IsSaved);
        Assert.False(duplicate.IsSaved);
        Assert.False(renamedOntoAnother.IsSaved);
        Assert.True(good.IsSaved);
        var after = (await ListsAsync(admin)).Reasons;
        Assert.Equal(9, after.Count);
        Assert.True(after.Single(r => r.Name == "Birthday").IsSensitive);
        Assert.Contains(after, r => r.Name == "Communion");
    }

    [Fact]
    public async Task A_new_Kind_with_a_picture_and_color_is_saved_and_comes_back_on_the_list_and_on_a_Timeline()
    {
        var (church, ada, fay) = await ChurchWithAConnectionAsync();
        var admin = CallAsAdmin(church);
        var kinds = (await ListsAsync(admin)).Kinds.Select(KindOf).ToList();

        var result = await admin.GetRequiredService<ISaveKindsService>().SaveAsync([.. kinds, new KindDraft(null, "Coffee", KindPicture.SpeechBubble, KindColor.Rust)]);

        Assert.True(result.IsSaved);
        var coffee = (await ListsAsync(admin)).Kinds.Single(k => k.Name == "Coffee");
        Assert.Equal((KindPicture.SpeechBubble, KindColor.Rust, true), (coffee.Picture, coffee.Color, coffee.CanRemove));
        await using (var context = church.Context())
        {
            context.Connections.Add(new Connection
            {
                Date = new DateOnly(2026, 12, 15), CaregiverId = ada, KindId = coffee.Id, ReasonId = await church.ReasonIdAsync("We Care"), Outcome = Abstractions.LogConnection.Outcome.Completed,
                TeamId = await church.TeamIdAsync("We Care Committee"), LoggedByLoginId = church.AdminLoginId, LoggedAt = Clock.GetUtcNow(), Visitees = [new ConnectionVisitee { PersonId = fay }],
            });
            await context.SaveChangesAsync();
        }

        var mark = (await admin.GetRequiredService<IGetPersonTimelineService>().GetAsync(fay))!.Marks.Single(m => m.KindName == "Coffee");
        Assert.Equal((KindPicture.SpeechBubble, KindColor.Rust), (mark.KindPicture, mark.KindColor));
    }

    [Fact]
    public async Task A_new_Kind_without_a_picture_or_a_color_or_with_one_outside_the_set_is_refused()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var kinds = (await ListsAsync(admin)).Kinds.Select(KindOf).ToList();
        var save = admin.GetRequiredService<ISaveKindsService>();

        var noPicture = await save.SaveAsync([.. kinds, new KindDraft(null, "Coffee", null, KindColor.Rust)]);
        var noColor = await save.SaveAsync([.. kinds, new KindDraft(null, "Coffee", KindPicture.House, null)]);
        var badPicture = await save.SaveAsync([.. kinds, new KindDraft(null, "Coffee", (KindPicture)99, KindColor.Rust)]);
        var badColor = await save.SaveAsync([.. kinds, new KindDraft(null, "Coffee", KindPicture.House, (KindColor)99)]);

        Assert.All(new[] { noPicture, noColor, badPicture, badColor }, r => Assert.False(r.IsSaved));
        Assert.Equal(4, (await ListsAsync(admin)).Kinds.Count);
    }

    [Fact]
    public async Task The_four_starting_Kinds_keep_their_marks_and_the_mark_choices_are_the_fixed_sets()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);

        var kinds = (await ListsAsync(admin)).Kinds;
        var choices = await admin.GetRequiredService<IGetKindMarkChoicesService>().GetAsync();
        // Saving the list as it is, with other marks in the drafts, must not change a mark that is already there.
        await admin.GetRequiredService<ISaveKindsService>().SaveAsync(kinds.Select(k => new KindDraft(k.Id, k.Name, KindPicture.SpeechBubble, KindColor.Olive)).ToList());

        Assert.Equal(
            [("Visit", KindPicture.House, KindColor.Indigo), ("Call", KindPicture.Phone, KindColor.Blue), ("Card", KindPicture.Envelope, KindColor.Rust), ("Message", KindPicture.SpeechBubble, KindColor.Olive)],
            (await ListsAsync(admin)).Kinds.Select(k => (k.Name, k.Picture, k.Color)).ToArray());
        Assert.Equal(Enum.GetValues<KindPicture>(), choices.Pictures);
        Assert.Equal(Enum.GetValues<KindColor>(), choices.Colors);
    }

    [Fact]
    public async Task Marking_a_Reason_Sensitive_shows_it_to_a_Role_without_access_as_the_neutral_label()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var team = await church.TeamIdAsync("We Care Committee");
        await using (var context = church.Context())
        {
            context.Needs.Add(new Need { PersonId = olga, TeamId = team, ReasonId = await church.ReasonIdAsync("Hospital"), Text = "Bring the post", RaisedOn = new DateOnly(2026, 12, 10), RaisedByLoginId = church.AdminLoginId });
            await context.SaveChangesAsync();
        }

        await OpenFieldToRoleAsync(church, BuiltInField.Reason, "Viewer");
        var viewer = Call(church, await AddLoginAsync(church, "viewer@example.org"));
        var before = (await viewer.GetRequiredService<IGetPersonService>().GetAsync(olga))!.OpenNeeds.Single();
        var admin = CallAsAdmin(church);
        var reasons = (await ListsAsync(admin)).Reasons;
        await admin.GetRequiredService<ISaveReasonsService>().SaveAsync(reasons.Select(r => ReasonOf(r) with { IsSensitive = r.IsSensitive || r.Name == "Hospital" }).ToList());
        var after = (await Call(church, await AddLoginAsync(church, "viewer2@example.org")).GetRequiredService<IGetPersonService>().GetAsync(olga))!.OpenNeeds.Single();

        Assert.Equal("Hospital", before.Reason!.Label);
        Assert.True(after.Reason!.IsReplacement);
        Assert.Equal(LabelledItem.NeutralLabel, after.Reason.Label);
    }

    [Fact]
    public async Task Unticking_Active_on_a_Membership_status_takes_its_Persons_out_of_Uncovered()
    {
        var small = await SmallChurchAsync();
        var admin = CallAsAdmin(small.Church);
        Assert.Contains("Dov Dunstead", (await admin.GetRequiredService<IGetRulesService>().GetAsync()).UncoveredNames);
        var statuses = (await ListsAsync(admin)).MembershipStatuses;

        var result = await admin.GetRequiredService<ISaveMembershipStatusesService>().SaveAsync(
            statuses.Select(s => StatusOf(s) with { CountsAsActive = s.CountsAsActive && s.Name != "Child" }).ToList());

        Assert.True(result.IsSaved);
        var uncovered = (await admin.GetRequiredService<IGetRulesService>().GetAsync()).UncoveredNames;
        Assert.DoesNotContain("Dov Dunstead", uncovered);
        Assert.DoesNotContain("Gus Fenwick", uncovered);
        Assert.Contains("Bram Bramford", uncovered);
    }

    [Fact]
    public async Task An_ongoing_Circumstance_type_has_no_review_period_and_a_temporary_one_needs_one_from_1_to_365_days()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var types = (await ListsAsync(admin)).CircumstanceTypes.Select(TypeOf).ToList();
        var save = admin.GetRequiredService<ISaveCircumstanceTypesService>();

        var ongoing = await save.SaveAsync(types.Select(t => t.Name == "In hospital" ? t with { IsTemporary = false, DefaultReviewDays = 14 } : t).ToList());
        var zero = await save.SaveAsync([.. types, new CircumstanceTypeDraft(null, "Away", true, 0, false)]);
        var tooLong = await save.SaveAsync([.. types, new CircumstanceTypeDraft(null, "Away", true, 366, false)]);
        var missing = await save.SaveAsync([.. types, new CircumstanceTypeDraft(null, "Away", true, null, false)]);
        var edge = await save.SaveAsync((await ListsAsync(admin)).CircumstanceTypes.Select(TypeOf).Concat([new CircumstanceTypeDraft(null, "Away", true, 365, true)]).ToList());

        Assert.True(ongoing.IsSaved);
        Assert.False(zero.IsSaved);
        Assert.False(tooLong.IsSaved);
        Assert.False(missing.IsSaved);
        Assert.True(edge.IsSaved);
        var after = (await ListsAsync(admin)).CircumstanceTypes;
        Assert.Null(after.Single(t => t.Name == "In hospital").DefaultReviewDays);
        Assert.False(after.Single(t => t.Name == "In hospital").IsTemporary);
        Assert.Equal((true, (int?)365, true), (after.Single(t => t.Name == "Away").IsTemporary, after.Single(t => t.Name == "Away").DefaultReviewDays, after.Single(t => t.Name == "Away").IsSensitive));
    }

    [Fact]
    public async Task Another_churchs_words_are_never_returned_or_changed()
    {
        var church = await NewChurchAsync();
        var other = await NewChurchAsync("Another Church");
        var theirReason = await other.ReasonIdAsync("Hospital");
        var admin = CallAsAdmin(church);
        var reasons = (await ListsAsync(admin)).Reasons.Select(ReasonOf).ToList();

        var result = await admin.GetRequiredService<ISaveReasonsService>().SaveAsync([.. reasons, new ReasonDraft(theirReason, "Taken", false)]);
        var preview = await admin.GetRequiredService<IPreviewListRenameService>().PreviewAsync(ConfiguredList.Reasons, theirReason, "Taken");

        Assert.False(result.IsSaved);
        Assert.Equal(0, preview.RuleCount + preview.OtherCount);
        await using var context = other.Context();
        Assert.Equal("Hospital", (await context.Reasons.SingleAsync(r => r.Id == theirReason)).Name);
    }

    [Fact]
    public async Task Every_Lists_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator()
    {
        var church = await NewChurchAsync();
        var reasonId = await church.ReasonIdAsync("Hospital");

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["get"] = () => scope.GetRequiredService<IGetListsService>().GetAsync(),
                ["preview"] = () => scope.GetRequiredService<IPreviewListRenameService>().PreviewAsync(ConfiguredList.Reasons, reasonId, "Visit in hospital"),
                ["choices"] = () => scope.GetRequiredService<IGetKindMarkChoicesService>().GetAsync(),
                ["kinds"] = () => scope.GetRequiredService<ISaveKindsService>().SaveAsync([]),
                ["reasons"] = () => scope.GetRequiredService<ISaveReasonsService>().SaveAsync([]),
                ["statuses"] = () => scope.GetRequiredService<ISaveMembershipStatusesService>().SaveAsync([]),
                ["circumstances"] = () => scope.GetRequiredService<ISaveCircumstanceTypesService>().SaveAsync([]),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }
        }

        Assert.Equal(8, (await ListsAsync(CallAsAdmin(church))).Reasons.Count);
    }
}
