using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Settings;

/// <summary>What a new church starts with.</summary>
public class DefaultConfigurationTests : DatabaseTest
{
    private async Task<int> NewChurchAsync()
    {
        var processor = new CreateChurchWithDefaultsProcessor(Database.Options, Clock);
        return await processor.CreateAsync("The Invented Church", new DateOnly(2026, 12, 20));
    }

    [Fact]
    public async Task A_new_church_has_the_default_settings_and_every_fine_tuning_value_at_its_default()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var church = await context.Churches.SingleAsync(c => c.Id == churchId);

        Assert.Equal("The Invented Church", church.Name);
        Assert.Equal(12, church.TimelineMonths);
        Assert.Equal(30, church.ImportReminderDays);
        Assert.False(church.NotesEnabled);
        Assert.Equal(25, church.FineTuning.DueSoonSharePercent);
        Assert.Equal(2, church.FineTuning.DueSoonFewestDays);
        Assert.Equal(30, church.FineTuning.DueSoonMostDays);
        Assert.Equal(3, church.FineTuning.SmallSetMostCaregivers);
        Assert.Equal(7, church.FineTuning.CircumstanceReviewLeadDays);
        Assert.Equal(20, church.FineTuning.InsightsMinimumConnectionsWithMood);
        Assert.Equal(50, church.FineTuning.InsightsLittleLatePercent);
        Assert.Equal(3, church.FineTuning.ContinuityWindowConnections);
    }

    [Fact]
    public async Task The_four_starting_Kinds_have_their_pictures_and_colors_and_only_Visit_and_Call_offer_Mood()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var kinds = await context.Kinds.OrderBy(k => k.SortOrder).ToListAsync();

        Assert.Equal(
            [
                ("Visit", KindPicture.House, KindColor.Indigo, true),
                ("Call", KindPicture.Phone, KindColor.Blue, true),
                ("Card", KindPicture.Envelope, KindColor.Rust, false),
                ("Message", KindPicture.SpeechBubble, KindColor.Olive, false),
            ],
            kinds.Select(k => (k.Name, k.Picture, k.Color, k.OffersMood)).ToArray());
    }

    [Fact]
    public async Task The_five_Mood_anchors_are_stored_per_church_in_face_order()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var anchors = await context.MoodAnchors.OrderBy(a => a.Face).ToListAsync();

        Assert.Equal(
            [(1, "Distressed"), (2, "Low"), (3, "Neutral"), (4, "Content"), (5, "Joyful")],
            anchors.Select(a => (a.Face, a.Phrase)).ToArray());
    }

    [Fact]
    public async Task The_lists_hold_the_starting_Reasons_Membership_statuses_and_Circumstance_types()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var reasons = await context.Reasons.OrderBy(r => r.SortOrder).ToListAsync();
        var statuses = await context.MembershipStatuses.OrderBy(s => s.SortOrder).ToListAsync();
        var types = await context.CircumstanceTypes.OrderBy(t => t.SortOrder).ToListAsync();

        Assert.Contains("Need", reasons.Select(r => r.Name));
        Assert.Equal(["Bereavement"], reasons.Where(r => r.IsSensitive).Select(r => r.Name));
        Assert.Equal(
            [("Member", true), ("Regular attender", true), ("Child", true), ("Inactive", false), ("Moved away", false), ("Deceased", false)],
            statuses.Select(s => (s.Name, s.CountsAsActive)).ToArray());
        Assert.Contains(types, t => t is { Name: "Home bound", IsTemporary: false });
        Assert.Contains(types, t => t is { Name: "In hospital", IsTemporary: true, DefaultReviewDays: 14 });
        Assert.Equal(["Grieving"], types.Where(t => t.IsSensitive).Select(t => t.Name));
    }

    [Fact]
    public async Task There_are_two_built_in_Roles_and_no_Coordinator_Role_and_Viewer_cannot_see_Insights()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var roles = await context.Roles.Include(r => r.Permissions).OrderBy(r => r.Name).ToListAsync();

        Assert.Equal(["Admin", "Viewer"], roles.Select(r => r.Name));
        Assert.Equal([BuiltInRole.Admin, BuiltInRole.Viewer], roles.Select(r => r.BuiltIn!.Value));
        Assert.Equal(
            [Permission.SeeCareLists, Permission.SeeTimelines],
            roles.Single(r => r.BuiltIn == BuiltInRole.Viewer).Permissions.Select(p => p.Permission).Order());
        Assert.Equal(
            Enum.GetValues<Permission>(),
            roles.Single(r => r.BuiltIn == BuiltInRole.Admin).Permissions.Select(p => p.Permission).Order());
    }

    [Fact]
    public async Task Field_privacy_starts_with_the_Team_Coordinator_ticked_for_the_private_fields_and_Viewer_given_none_and_only_Reason_and_Circumstance_may_print()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var rows = await context.FieldPrivacies.Include(p => p.Roles).ThenInclude(r => r.Role).ToListAsync();

        Assert.Equal(
            [BuiltInField.Note, BuiltInField.Mood, BuiltInField.Reason, BuiltInField.Circumstance, BuiltInField.SensitiveItems],
            rows.Select(r => r.BuiltInField!.Value).Order());
        Assert.Equal(
            [BuiltInField.Mood, BuiltInField.Reason, BuiltInField.Circumstance, BuiltInField.SensitiveItems],
            rows.Where(r => r.TeamCoordinatorSees).Select(r => r.BuiltInField!.Value).Order());
        Assert.All(rows, row => Assert.Equal([BuiltInRole.Admin], row.Roles.Select(r => r.Role!.BuiltIn!.Value)));
        Assert.Equal(
            [BuiltInField.Reason, BuiltInField.Circumstance],
            rows.Where(r => r.MayPrint).Select(r => r.BuiltInField!.Value).Order());
    }

    [Fact]
    public async Task The_example_Teams_have_their_types_no_Coordinator_and_there_is_a_ShelbyNext_Source_system()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var teams = await context.Teams.OrderBy(t => t.SortOrder).ToListAsync();
        var sourceSystem = await context.SourceSystems.SingleAsync();

        Assert.Equal(
            [("Elders", TeamType.Standing), ("We Care Committee", TeamType.Committee), ("Pastor", TeamType.Standing)],
            teams.Select(t => (t.Name, t.Type)).ToArray());
        Assert.All(teams, team => Assert.Null(team.CoordinatorId));
        Assert.Equal("ShelbyNext Membership", sourceSystem.Name);
    }

    [Fact]
    public async Task The_example_Rules_are_stored_as_the_parts_of_their_sentence()
    {
        var churchId = await NewChurchAsync();
        await using var context = Context(churchId);

        var rules = await context.Rules
            .Include(r => r.Team)
            .Include(r => r.AcceptedKinds).ThenInclude(a => a.Kind)
            .Include(r => r.CoveredMembershipStatuses).ThenInclude(c => c.MembershipStatus)
            .Include(r => r.CoveredCircumstanceTypes).ThenInclude(c => c.CircumstanceType)
            .OrderBy(r => r.Id)
            .ToListAsync();

        var yearly = Assert.Single(rules, r => r.Name == "Yearly Elder visit");
        Assert.Equal("Elders", yearly.Team!.Name);
        Assert.Equal(Unit.Household, yearly.Unit);
        Assert.Equal(Continuity.SameCaregiver, yearly.Continuity);
        Assert.Equal(365, yearly.IntervalDays);
        Assert.Equal(new DateOnly(2026, 12, 20), yearly.TookEffectOn);
        Assert.Equal(["Visit"], yearly.AcceptedKinds.Select(a => a.Kind!.Name));
        Assert.Equal(["Member"], yearly.CoveredMembershipStatuses.Select(c => c.MembershipStatus!.Name));
        Assert.Empty(yearly.CoveredCircumstanceTypes);

        var homeBound = Assert.Single(rules, r => r.Name == "Monthly home bound visit");
        Assert.Equal(Continuity.SmallSet, homeBound.Continuity);
        Assert.Equal(["Home bound"], homeBound.CoveredCircumstanceTypes.Select(c => c.CircumstanceType!.Name));
        Assert.Equal(4, rules.Count);
    }

    [Fact]
    public async Task Two_churches_each_get_their_own_copy_of_the_defaults()
    {
        var first = await NewChurchAsync();
        var second = await NewChurchAsync();

        await using var firstContext = Context(first);
        await using var secondContext = Context(second);

        Assert.Equal(4, await firstContext.Kinds.CountAsync());
        Assert.Equal(4, await secondContext.Kinds.CountAsync());
        var firstIds = await firstContext.Kinds.Select(k => k.Id).ToListAsync();
        var secondIds = await secondContext.Kinds.Select(k => k.Id).ToListAsync();
        Assert.Empty(firstIds.Intersect(secondIds));
    }
}
