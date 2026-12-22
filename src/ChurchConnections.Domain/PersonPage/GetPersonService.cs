using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>
/// Builds the Person page in one call. States, Lateness, Uncovered, who is going and Suggestions come from the rules
/// module; every private field is passed through <see cref="FieldAccess"/> before it leaves Domain. See
/// <see cref="IGetPersonService"/>.
/// </summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="snapshots">Loads the church's data and Fine tuning values for the rules module.</param>
/// <param name="currentAccess">Says who is calling and which Teams they coordinate.</param>
/// <param name="fieldAccess">Makes the privacy step for each Person.</param>
/// <param name="authorize">Answers what the caller may do, so the page offers only that.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class GetPersonService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor currentAccess,
    IGetFieldAccessProcessor fieldAccess,
    IAuthorizeActionProcessor authorize,
    TimeProvider time) : IGetPersonService
{
    /// <summary>
    /// The days an extension adds when a temporary type somehow has no default review period. A temporary type should
    /// always have one, so this is only a floor that keeps the control working.
    /// </summary>
    internal const int FallbackExtendDays = 30;

    /// <inheritdoc />
    public async Task<PersonDetail?> GetAsync(int personId, CancellationToken cancellationToken = default)
    {
        var caller = await currentAccess.RequireAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var person = await context.Persons.AsNoTracking().SingleOrDefaultAsync(p => p.Id == personId, cancellationToken);
        if (person is null)
        {
            return null;
        }

        var today = PersonPageClock.Today(time);
        var (snapshot, fineTuning) = await snapshots.LoadAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);
        var access = scope.For(personId);

        var names = await LoadNamesAsync(context, cancellationToken);
        PersonName NameOf(int id) => new(id, names.Persons.TryGetValue(id, out var n) ? n.FullName : string.Empty);

        var timelineMonths = await context.Churches.AsNoTracking()
            .Where(c => c.Id == context.CurrentChurchId).Select(c => c.TimelineMonths).SingleAsync(cancellationToken);

        // The Rules, the Care lists they sit on, and who is going and who is suggested on each.
        var states = RuleStates.GetStates(snapshot, fineTuning, today)
            .Where(s => s.Subject.Unit == Unit.Person ? s.Subject.Id == personId : s.Subject.Id == person.HouseholdId)
            .ToList();
        var openNeeds = CareNeeds.OpenNeeds(snapshot, today).Where(n => n.PersonId == personId).ToList();
        var teamsOfCaregiver = snapshot.Teams.Where(t => t.CaregiverIds.Contains(personId)).ToList();
        var teamIds = states.Select(s => snapshot.Rules.First(r => r.Id == s.RuleId).TeamId)
            .Concat(openNeeds.Select(n => n.TeamId))
            .Concat(teamsOfCaregiver.Where(t => t.Type == TeamType.Committee).Select(t => t.Id))
            .ToHashSet();
        var lists = teamIds.ToDictionary(id => id, id => TeamCare.Build(snapshot, fineTuning, today, id));
        var suggestions = teamIds.ToDictionary(
            id => id,
            id => CareSuggestions.ForTeam(snapshot, fineTuning, today, id).ToDictionary(s => s.RowKey));

        var ruleEntries = states
            .OrderByDescending(s => s.State).ThenByDescending(s => s.Lateness).ThenBy(s => s.Due).ThenBy(s => s.RuleId)
            .Select(state =>
            {
                var rule = snapshot.Rules.First(r => r.Id == state.RuleId);
                var row = lists[rule.TeamId].Rows.First(r => r.RuleId == state.RuleId && r.Subject == state.Subject);
                var suggested = row.GoingCaregiverId is null && suggestions[rule.TeamId].TryGetValue(row.Key, out var s) ? NameOf(s.CaregiverId) : null;
                return new PersonRuleEntry(
                    rule.Id,
                    names.Rules.GetValueOrDefault(rule.Id, string.Empty),
                    rule.Unit == Unit.Household,
                    rule.TeamId,
                    names.Teams.GetValueOrDefault(rule.TeamId, string.Empty),
                    state.State,
                    state.Due,
                    state.DaysUntilDue,
                    state.Last?.Date,
                    state.Last is { } last ? NameOf(last.CaregiverId) : null,
                    row.GoingCaregiverId is { } going ? NameOf(going) : null,
                    row.GoingCaregiverId is { } g && g == caller.PersonId,
                    suggested);
            })
            .ToList();

        // Needs. The text and Reason pass through the Reason field's privacy: a Sensitive Reason without access leaves with
        // its neutral label and without its text.
        var needEntries = openNeeds
            .OrderBy(n => n.RaisedOn).ThenBy(n => n.Id)
            .Select(need =>
            {
                var row = lists[need.TeamId].Rows.First(r => r.NeedId == need.Id);
                var (reason, text) = NeedFacing(access, names, need.ReasonId, names.NeedTexts.GetValueOrDefault(need.Id));
                var suggested = row.GoingCaregiverId is null && suggestions[need.TeamId].TryGetValue(row.Key, out var s) ? NameOf(s.CaregiverId) : null;
                return new PersonNeedEntry(
                    need.Id, text, reason, need.TeamId, names.Teams.GetValueOrDefault(need.TeamId, string.Empty), need.RaisedOn,
                    row.GoingCaregiverId is { } going ? NameOf(going) : null,
                    row.GoingCaregiverId is { } g && g == caller.PersonId,
                    suggested,
                    caller.IsAdmin || caller.CoordinatedTeamIds.Contains(need.TeamId));
            })
            .ToList();

        var lastSeen = snapshot.Connections
            .Where(c => c.Outcome == Abstractions.LogConnection.Outcome.Completed && !c.IsDeleted && c.Date <= today && c.VisiteeIds.Contains(personId))
            .OrderByDescending(c => c.Date).ThenByDescending(c => c.Id)
            .Select(c => new PersonLastSeen(
                c.Date,
                names.Kinds[c.KindId].Name, names.Kinds[c.KindId].Picture, names.Kinds[c.KindId].Color,
                NameOf(c.CaregiverId),
                names.Teams.GetValueOrDefault(c.TeamId, string.Empty)))
            .FirstOrDefault();

        // Circumstances in force. Hiding the field hides all of them; a Sensitive one reads as its neutral label.
        var upForReview = CircumstanceReviews.UpForReview(snapshot, fineTuning, today).Select(r => r.CircumstanceId).ToHashSet();
        var circumstances = new List<PersonCircumstanceEntry>();
        var visibleHeldTypeIds = new HashSet<int>();
        foreach (var c in snapshot.Circumstances.Where(c => c.PersonId == personId && c.StartDate <= today && (c.EndDate is null || today <= c.EndDate)).OrderBy(c => c.Id))
        {
            var type = names.CircumstanceTypes[c.CircumstanceTypeId];
            if (access.Circumstance(c.CircumstanceTypeId, type.Name, type.IsSensitive) is not { } shown)
            {
                continue;
            }

            visibleHeldTypeIds.Add(c.CircumstanceTypeId);
            circumstances.Add(new PersonCircumstanceEntry(
                c.Id, shown.Label, shown.IsReplacement, type.IsTemporary, c.StartDate, c.ReviewDate, upForReview.Contains(c.Id),
                type.DefaultReviewDays ?? FallbackExtendDays));
        }

        var preference = snapshot.Preferences.FirstOrDefault(p => p.PersonId == personId) is { } p
            ? new PersonPreferenceEntry(p.Kind, p.NamedCaregiverId is { } named ? NameOf(named) : null)
            : null;

        var members = snapshot.Persons
            .Where(m => m.HouseholdId == person.HouseholdId && m.Id != personId && !m.IsDeleted)
            .OrderBy(m => m.Id)
            .Select(m => new PersonHouseholdMember(m.Id, NameOf(m.Id).Name, names.Statuses.GetValueOrDefault(m.MembershipStatusId, string.Empty)))
            .ToList();

        var asCaregiver = BuildCaregiverPart(snapshot, teamsOfCaregiver, lists, personId, names, scope);

        var customFields = await LoadCustomFieldsAsync(context, personId, access, cancellationToken);

        var permissions = await BuildPermissionsAsync(caller, cancellationToken);
        var options = await BuildOptionsAsync(context, caller, personId, visibleHeldTypeIds, snapshot, names, cancellationToken);

        return new PersonDetail(
            person.Id,
            person.FirstName,
            names.Persons[person.Id].FullName,
            names.Statuses.GetValueOrDefault(person.MembershipStatusId, string.Empty),
            person.HouseholdId,
            names.Households.GetValueOrDefault(person.HouseholdId, (string.Empty, null)).Name,
            names.Households.GetValueOrDefault(person.HouseholdId, (string.Empty, null)).Address,
            person.Phone,
            person.Email,
            today,
            timelineMonths,
            members,
            ruleEntries,
            RuleCoverage.Uncovered(snapshot, today).Contains(personId),
            needEntries,
            lastSeen,
            circumstances,
            preference,
            asCaregiver,
            customFields,
            permissions,
            options);
    }

    /// <summary>
    /// What leaves Domain for a Need's Reason and text. The text is withheld when the Reason is Sensitive and the caller
    /// has no access to it; a withheld text always comes with the neutral label, even when the Reason field is hidden, so
    /// the page can still say a Need exists.
    /// </summary>
    internal static (LabelledItem? Reason, string? Text) NeedFacing(FieldAccess access, PersonPageNames names, int reasonId, string? text)
    {
        var reason = names.Reasons[reasonId];
        var shown = access.Reason(reasonId, reason.Name, reason.IsSensitive);
        if (reason.IsSensitive && (shown is null || shown.IsReplacement))
        {
            return (shown ?? LabelledItem.Replacement, null);
        }

        return (shown, text);
    }

    private static PersonCaregiverPart? BuildCaregiverPart(
        CareSnapshot snapshot,
        List<TeamInput> teams,
        Dictionary<int, TeamCareList> lists,
        int personId,
        PersonPageNames names,
        FieldAccessScope scope)
    {
        if (teams.Count == 0)
        {
            return null;
        }

        string Household(int householdId) => $"The {names.Households.GetValueOrDefault(householdId, (string.Empty, null)).Name} household";
        int MemberOf(int householdId) => snapshot.Persons.Where(m => m.HouseholdId == householdId).OrderBy(m => m.Id).First().Id;

        var standing = snapshot.StandingAssignments
            .Where(s => s.CaregiverId == personId && !s.IsDeleted)
            .OrderBy(s => s.TeamId).ThenBy(s => s.Id)
            .Select(s => s.PersonId is { } single
                ? new PersonStandingEntry(names.Teams.GetValueOrDefault(s.TeamId, string.Empty), names.Persons[single].FullName, single)
                : new PersonStandingEntry(names.Teams.GetValueOrDefault(s.TeamId, string.Empty), Household(s.HouseholdId!.Value), MemberOf(s.HouseholdId.Value)))
            .ToList();

        var needs = snapshot.Needs.ToDictionary(n => n.Id);
        var assignments = new List<PersonAssignmentEntry>();
        foreach (var team in teams.Where(t => t.Type == TeamType.Committee).OrderBy(t => t.Id))
        {
            foreach (var row in lists[team.Id].Rows.Where(r => r.GoingSource == GoingSource.Assignment && r.GoingCaregiverId == personId))
            {
                var teamName = names.Teams.GetValueOrDefault(team.Id, string.Empty);
                var who = row.Subject.Unit == Unit.Household ? Household(row.Subject.Id) : names.Persons[row.Subject.Id].FullName;
                var link = row.Subject.Unit == Unit.Household ? MemberOf(row.Subject.Id) : row.Subject.Id;
                if (row.NeedId is { } needId)
                {
                    var need = needs[needId];
                    var (_, text) = NeedFacing(scope.For(need.PersonId), names, need.ReasonId, names.NeedTexts.GetValueOrDefault(needId));
                    assignments.Add(new PersonAssignmentEntry(teamName, who, link, null, null, text));
                }
                else
                {
                    assignments.Add(new PersonAssignmentEntry(teamName, who, link, row.State!.State, names.Rules.GetValueOrDefault(row.RuleId!.Value, string.Empty), null));
                }
            }
        }

        return new PersonCaregiverPart(
            teams.Select(t => names.Teams.GetValueOrDefault(t.Id, string.Empty)).ToList(),
            standing,
            assignments);
    }

    private static async Task<List<PersonCustomFieldEntry>> LoadCustomFieldsAsync(
        ChurchConnectionsContext context, int personId, FieldAccess access, CancellationToken cancellationToken)
    {
        var values = await context.CustomFieldValues.AsNoTracking()
            .Where(v => v.PersonId == personId)
            .Select(v => new { v.CustomFieldDefinitionId, Name = v.CustomFieldDefinition!.Name, v.Value })
            .ToListAsync(cancellationToken);

        // A field the caller may not see is not in the list, so it is not counted either.
        return values
            .Select(v => new { v.Name, Value = access.CustomField(v.CustomFieldDefinitionId, v.Value) })
            .Where(v => v.Value is not null)
            .OrderBy(v => v.Name)
            .Select(v => new PersonCustomFieldEntry(v.Name, v.Value!))
            .ToList();
    }

    private async Task<PersonPermissions> BuildPermissionsAsync(CurrentAccess caller, CancellationToken cancellationToken)
    {
        var mayChange = await authorize.MayChangeCircumstanceOrPreferenceAsync(cancellationToken);
        var mayChangeSettings = await authorize.MayChangeSettingsAsync(cancellationToken);
        var canLog = caller.IsAdmin || (caller.PersonId is not null && caller.CaregiverTeamIds.Count > 0);
        var canRaise = caller.IsAdmin || caller.CoordinatedTeamIds.Count > 0;
        return new PersonPermissions(canLog, mayChange, mayChange, canRaise, mayChangeSettings);
    }

    private static async Task<PersonFormOptions> BuildOptionsAsync(
        ChurchConnectionsContext context,
        CurrentAccess caller,
        int personId,
        HashSet<int> visibleHeldTypeIds,
        CareSnapshot snapshot,
        PersonPageNames names,
        CancellationToken cancellationToken)
    {
        var mayChange = caller.IsAdmin || caller.CoordinatedTeamIds.Count > 0;

        // Circumstance types, Reasons and Caregivers are offered by name to a caller who may use the form: they must be
        // able to choose one, so the privacy of the Reason and Circumstance fields does not hide a choice. Types the
        // Person already has are left out, as far as the caller can see them: leaving out one they cannot see would show
        // it is there, so adding a hidden duplicate is refused instead.
        var circumstanceTypes = mayChange
            ? (await context.CircumstanceTypes.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToListAsync(cancellationToken))
                .Where(t => !visibleHeldTypeIds.Contains(t.Id))
                .Select(t => new PersonCircumstanceOption(t.Id, t.Name, t.IsTemporary, t.DefaultReviewDays))
                .ToList()
            : [];
        var teams = caller.IsAdmin
            ? await context.Teams.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Id).Select(t => new PersonChoice(t.Id, t.Name)).ToListAsync(cancellationToken)
            : await context.Teams.AsNoTracking().Where(t => caller.CoordinatedTeamIds.Contains(t.Id)).OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
                .Select(t => new PersonChoice(t.Id, t.Name)).ToListAsync(cancellationToken);
        var reasons = teams.Count > 0
            ? await context.Reasons.AsNoTracking().OrderBy(r => r.SortOrder).ThenBy(r => r.Id).Select(r => new PersonChoice(r.Id, r.Name)).ToListAsync(cancellationToken)
            : [];
        var caregivers = mayChange
            ? snapshot.Teams.SelectMany(t => t.CaregiverIds).Where(id => id != personId).Distinct()
                .Select(id => new PersonName(id, names.Persons.TryGetValue(id, out var n) ? n.FullName : string.Empty))
                .OrderBy(n => n.Name).ToList()
            : [];
        var statuses = caller.IsAdmin
            ? await context.MembershipStatuses.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.Id).Select(s => new PersonChoice(s.Id, s.Name)).ToListAsync(cancellationToken)
            : [];

        return new PersonFormOptions(circumstanceTypes, teams, reasons, caregivers, statuses);
    }

    private static async Task<PersonPageNames> LoadNamesAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        // History still reads as written, so retired Kinds, Reasons, Teams and types are named here too.
        var persons = await context.Persons.AsNoTracking().IncludingDeleted()
            .Select(p => new { p.Id, p.FirstName, p.LastName, p.HouseholdId }).ToListAsync(cancellationToken);
        var households = await context.Households.AsNoTracking().IncludingDeleted().Select(h => new { h.Id, h.Name, h.Address }).ToListAsync(cancellationToken);
        var teams = await context.Teams.AsNoTracking().IncludingDeleted().Select(t => new { t.Id, t.Name }).ToListAsync(cancellationToken);
        var rules = await context.Rules.AsNoTracking().IncludingDeleted().Select(r => new { r.Id, r.Name }).ToListAsync(cancellationToken);
        var statuses = await context.MembershipStatuses.AsNoTracking().IncludingDeleted().Select(s => new { s.Id, s.Name }).ToListAsync(cancellationToken);
        var kinds = await context.Kinds.AsNoTracking().IncludingDeleted().Select(k => new { k.Id, k.Name, k.Picture, k.Color }).ToListAsync(cancellationToken);
        var reasons = await context.Reasons.AsNoTracking().IncludingDeleted().Select(r => new { r.Id, r.Name, r.IsSensitive }).ToListAsync(cancellationToken);
        var types = await context.CircumstanceTypes.AsNoTracking().IncludingDeleted()
            .Select(t => new { t.Id, t.Name, t.IsSensitive, t.IsTemporary, t.DefaultReviewDays }).ToListAsync(cancellationToken);
        var needTexts = await context.Needs.AsNoTracking().Select(n => new { n.Id, n.Text }).ToListAsync(cancellationToken);

        return new PersonPageNames
        {
            Persons = persons.ToDictionary(p => p.Id, p => (p.FirstName, FullName: $"{p.FirstName} {p.LastName}")),
            Households = households.ToDictionary(h => h.Id, h => (h.Name, h.Address)),
            Teams = teams.ToDictionary(t => t.Id, t => t.Name),
            Rules = rules.ToDictionary(r => r.Id, r => r.Name),
            Statuses = statuses.ToDictionary(s => s.Id, s => s.Name),
            Kinds = kinds.ToDictionary(k => k.Id, k => (k.Name, k.Picture, k.Color)),
            Reasons = reasons.ToDictionary(r => r.Id, r => (r.Name, r.IsSensitive)),
            CircumstanceTypes = types.ToDictionary(t => t.Id, t => (t.Name, t.IsSensitive, t.IsTemporary, t.DefaultReviewDays)),
            NeedTexts = needTexts.ToDictionary(n => n.Id, n => n.Text),
        };
    }
}
