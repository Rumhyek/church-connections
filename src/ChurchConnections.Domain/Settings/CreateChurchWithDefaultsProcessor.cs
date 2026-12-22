using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Creates a church and its starting configuration. See <see cref="ICreateChurchWithDefaultsProcessor"/>.</summary>
/// <param name="options">The context options. A context is opened for the new church, which is not the signed-in one.</param>
/// <param name="time">The clock, for audit entries.</param>
public sealed class CreateChurchWithDefaultsProcessor(
    DbContextOptions<ChurchConnectionsContext> options,
    TimeProvider time) : ICreateChurchWithDefaultsProcessor
{
    /// <inheritdoc />
    public async Task<int> CreateAsync(string name, DateOnly today, CancellationToken cancellationToken = default)
    {
        // Created in the scope of no church, since the church is itself the scope; the rest is written in its own scope.
        var church = new Church { Name = name };
        await using (var unscoped = ChurchConnectionsContext.ForChurch(options, null, null, time))
        {
            unscoped.Churches.Add(church);
            await unscoped.SaveChangesAsync(cancellationToken);
        }

        await using var context = ChurchConnectionsContext.ForChurch(options, church.Id, null, time);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var sourceSystem = new SourceSystem { Name = "ShelbyNext Membership" };
        context.SourceSystems.Add(sourceSystem);

        var member = Status("Member", true, 1, isInNewRule: true);
        var attender = Status("Regular attender", true, 2, isInNewRule: true);
        var child = Status("Child", true, 3);
        context.MembershipStatuses.AddRange(member, attender, child, Status("Inactive", false, 4), Status("Moved away", false, 5), Status("Deceased", false, 6));

        var visit = Kind("Visit", KindPicture.House, KindColor.Indigo, true, 1, isDefault: true);
        var call = Kind("Call", KindPicture.Phone, KindColor.Blue, true, 2);
        var card = Kind("Card", KindPicture.Envelope, KindColor.Rust, false, 3);
        var message = Kind("Message", KindPicture.SpeechBubble, KindColor.Olive, false, 4);
        context.Kinds.AddRange(visit, call, card, message);

        var elderVisit = Reason("Elder visit", false, 1);
        var weCare = Reason("We Care", false, 2);
        var hospital = Reason("Hospital", false, 3);
        var bereavement = Reason("Bereavement", true, 4);
        var newBaby = Reason("New baby", false, 5);
        var communion = Reason("Communion", false, 6);
        var newMember = Reason("New member", false, 7);
        // A Need must carry a Reason, so there is one for a Need raised without a more specific one.
        var need = Reason("Need", false, 8);
        context.Reasons.AddRange(elderVisit, weCare, hospital, bereavement, newBaby, communion, newMember, need);

        var homeBound = CircumstanceType("Home bound", false, null, false, 1);
        var inHospital = CircumstanceType("In hospital", true, 14, false, 2);
        var surgery = CircumstanceType("Recovering from surgery", true, 30, false, 3);
        var babyType = CircumstanceType("New baby", true, 90, false, 4);
        var grieving = CircumstanceType("Grieving", true, 60, true, 5);
        var newMemberType = CircumstanceType("New member", true, 30, false, 6);
        context.CircumstanceTypes.AddRange(homeBound, inHospital, surgery, babyType, grieving, newMemberType);

        string[] anchors = ["Distressed", "Low", "Neutral", "Content", "Joyful"];
        context.MoodAnchors.AddRange(anchors.Select((phrase, index) => new MoodAnchor { Face = index + 1, Phrase = phrase }));

        var admin = new Role { Name = "Admin", BuiltIn = BuiltInRole.Admin };
        admin.Permissions.AddRange(Enum.GetValues<Permission>().Select(permission => new RolePermission { Permission = permission }));
        var viewer = new Role { Name = "Viewer", BuiltIn = BuiltInRole.Viewer };
        viewer.Permissions.AddRange([new RolePermission { Permission = Permission.SeeCareLists }, new RolePermission { Permission = Permission.SeeTimelines }]);
        context.Roles.AddRange(admin, viewer);

        // Admin sees everything. The Team Coordinator column is ticked for the private fields except notes, so a
        // Coordinator can read back the Reason of a Need they raise. Viewer sees none of them until an Admin opens them.
        // Reason and Circumstance may print; Sensitive items, Mood and the note do not.
        foreach (var (field, coordinatorSees) in new[]
        {
            (BuiltInField.Note, false), (BuiltInField.Mood, true), (BuiltInField.Reason, true),
            (BuiltInField.Circumstance, true), (BuiltInField.SensitiveItems, true),
        })
        {
            var privacy = new FieldPrivacy { BuiltInField = field, MayPrint = field is BuiltInField.Reason or BuiltInField.Circumstance, TeamCoordinatorSees = coordinatorSees };
            privacy.Roles.Add(new FieldPrivacyRole { Role = admin });
            context.FieldPrivacies.Add(privacy);
        }

        var elders = new Team { Name = "Elders", Type = TeamType.Standing, SortOrder = 1 };
        var weCareCommittee = new Team { Name = "We Care Committee", Type = TeamType.Committee, SortOrder = 2 };
        var pastor = new Team { Name = "Pastor", Type = TeamType.Standing, SortOrder = 3 };
        context.Teams.AddRange(elders, weCareCommittee, pastor);

        context.Rules.AddRange(
            NewRule("Yearly Elder visit", elders, Unit.Household, Continuity.SameCaregiver, 365, today,
                [visit], [elderVisit], [member], []),
            NewRule("Monthly home bound visit", weCareCommittee, Unit.Person, Continuity.SmallSet, 30, today,
                [visit], [weCare], [member, attender], [homeBound]),
            NewRule("New member visit", pastor, Unit.Person, Continuity.SameCaregiver, 30, today,
                [visit], [newMember], [member, attender], [newMemberType]),
            NewRule("Weekly hospital visit", pastor, Unit.Person, Continuity.SameCaregiver, 7, today,
                [visit], [hospital], [member, attender], [inHospital]));

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return church.Id;
    }

    private static MembershipStatus Status(string name, bool countsAsActive, int sortOrder, bool isInNewRule = false) =>
        new() { Name = name, CountsAsActive = countsAsActive, SortOrder = sortOrder, IsInNewRule = isInNewRule };

    private static Kind Kind(string name, KindPicture picture, KindColor color, bool offersMood, int sortOrder, bool isDefault = false) =>
        new() { Name = name, Picture = picture, Color = color, OffersMood = offersMood, SortOrder = sortOrder, IsDefault = isDefault };

    private static Reason Reason(string name, bool isSensitive, int sortOrder) =>
        new() { Name = name, IsSensitive = isSensitive, SortOrder = sortOrder };

    private static CircumstanceType CircumstanceType(string name, bool isTemporary, int? reviewDays, bool isSensitive, int sortOrder) =>
        new() { Name = name, IsTemporary = isTemporary, DefaultReviewDays = reviewDays, IsSensitive = isSensitive, SortOrder = sortOrder };

    private static Rule NewRule(
        string name, Team team, Unit unit, Continuity continuity, int intervalDays, DateOnly today,
        Kind[] kinds, Reason[] reasons, MembershipStatus[] statuses, CircumstanceType[] circumstanceTypes) =>
        new()
        {
            Name = name,
            Team = team,
            Unit = unit,
            Continuity = continuity,
            IntervalDays = intervalDays,
            TookEffectOn = today,
            AcceptedKinds = kinds.Select(kind => new RuleAcceptedKind { Kind = kind }).ToList(),
            AcceptedReasons = reasons.Select(reason => new RuleAcceptedReason { Reason = reason }).ToList(),
            CoveredMembershipStatuses = statuses.Select(status => new RuleCoveredMembershipStatus { MembershipStatus = status }).ToList(),
            CoveredCircumstanceTypes = circumstanceTypes.Select(type => new RuleCoveredCircumstanceType { CircumstanceType = type }).ToList(),
        };
}
