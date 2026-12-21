namespace ChurchConnections.Prototype.Data;

// PROTOTYPE: a mutable, per-circuit copy of each Team's Care list, so a variant can accept a Suggestion,
// change the Caregiver or mark a row logged and see it at once. In memory only; lost on reload.
// When Settings asks to pad Care lists (PrototypeSettings.StressRows), invented rows follow the real ones.
public class CareListSession : IDisposable
{
    private readonly PrototypeSettings settings;
    private readonly Dictionary<string, List<CareListRow>> byTeam = [];
    private readonly Dictionary<string, List<CareListRow>> padByTeam = [];
    private int paddedTo;

    public CareListSession(PrototypeSettings settings)
    {
        this.settings = settings;
        paddedTo = settings.StressRows;
        settings.Changed += OnSettingsChanged;
    }

    public event Action? Changed;

    // How many Households each Elder has a Standing assignment for in the test data.
    public const int HouseholdsPerElder = 50;

    // Elder Households with no Standing assignment yet in the test data (new members waiting for an Elder).
    public const int UnassignedElderHouseholds = 6;

    // Ordered: Needs, then Overdue by Lateness, then Due soon, then Current.
    public IReadOnlyList<CareListRow> Rows(Team team)
    {
        if (!byTeam.TryGetValue(team.Key, out var rows))
        {
            rows = PrototypeData.CareRows.Where(r => r.TeamKey == team.Key).Select(r => new CareListRow(r, Months)).ToList();
            byTeam[team.Key] = rows;
        }

        IEnumerable<CareListRow> all = rows;
        // Elders always carry a realistic load: HouseholdsPerElder each, the rest invented.
        var want = team.Key == "elders" ? Math.Max(settings.StressRows, HouseholdsPerElder * team.CaregiverIds.Length + UnassignedElderHouseholds) : settings.StressRows;
        if (want > rows.Count)
        {
            if (!padByTeam.TryGetValue(team.Key, out var pad))
            {
                pad = Pad(team, rows, want - rows.Count);
                padByTeam[team.Key] = pad;
            }
            all = rows.Concat(pad);
        }
        return all.OrderBy(r => r.Rank).ThenByDescending(r => r.Lateness).ToList();
    }

    // Every Caregiver in the Team, in the Team's order, with the rows assigned to them and the rows suggested for them.
    public IReadOnlyList<CaregiverLoad> Caregivers(Team team)
    {
        var rows = Rows(team);
        return team.CaregiverIds
            .Select(id => new CaregiverLoad(
                PrototypeData.PersonById(id),
                rows.Count(r => r.AssignedId == id),
                rows.Count(r => r.AssignedId is null && r.SuggestedId == id)))
            .ToList();
    }

    // The Team's counts by state, and how many due rows (Need, Overdue, Due soon) have no one going yet.
    public TeamCounts Counts(Team team)
    {
        var rows = Rows(team);
        return new TeamCounts(
            rows.Count(r => r.Rank == 0),
            rows.Count(r => r.Rank == 1),
            rows.Count(r => r.Rank == 2),
            rows.Count(r => r.Rank == 3),
            rows.Count(r => r.Rank <= 2 && r.AssignedId is null));
    }

    // Give these rows' Standing assignment to a Caregiver, or to no one (null: Unassigned).
    public void SetStanding(IEnumerable<CareListRow> rows, int? caregiverId)
    {
        foreach (var row in rows)
        {
            row.StandingCaregiverId = caregiverId;
            row.AssignedId = caregiverId;
        }
        Changed?.Invoke();
    }

    public void SetStanding(CareListRow row, int? caregiverId) => SetStanding([row], caregiverId);

    public void Assign(CareListRow row, int caregiverId)
    {
        row.AssignedId = caregiverId;
        Changed?.Invoke();
    }

    public void AcceptSuggestion(CareListRow row)
    {
        if (row.SuggestedId is { } id) Assign(row, id);
    }

    public void Unassign(CareListRow row)
    {
        row.AssignedId = null;
        Changed?.Invoke();
    }

    // A completed Connection today by the row's Caregiver (assigned, else suggested, else the signed-in user).
    // The row becomes Current; a Need closes.
    public void MarkLogged(CareListRow row)
    {
        var by = row.AssignedId ?? row.SuggestedId ?? PrototypeData.CurrentUserId;
        row.AssignedId = by;
        row.LastDate = PrototypeData.Today;
        row.LastCaregiverId = by;
        row.NeedClosed = row.NeedText is not null;
        var kind = row.Rule?.Kind == "Card or Call" ? "Call" : row.Rule?.Kind ?? "Visit";
        row.AddConnection(new Connection(0, PrototypeData.Today, by, row.VisiteeIds.ToArray(), kind, row.Rule?.Reason ?? "Need", "Completed", null, null, row.TeamKey));
        Changed?.Invoke();
    }

    public void Reset()
    {
        byTeam.Clear();
        padByTeam.Clear();
        Changed?.Invoke();
    }

    public void Dispose() => settings.Changed -= OnSettingsChanged;

    private int Months() => settings.TimelineMonths;

    private void OnSettingsChanged()
    {
        if (settings.StressRows != paddedTo)
        {
            paddedTo = settings.StressRows;
            padByTeam.Clear();
        }
        Changed?.Invoke();
    }

    private static readonly string[] NeedTexts =
    [
        "Had a fall at home; asked for a call",
        "Moving into assisted living next month",
        "Lost a sister last week; would welcome a card",
        "Home from hospital and would like a visit",
        "Car off the road; needs a lift to church",
        "Asked to talk with someone about a family worry",
        "New to the area; asked about the church",
    ];

    // Invented rows for one Team, generated once per setting value and deterministic for the same count.
    // Their Href is a real row of the same Team and Rule (a stand-in Person page), so it never 404s.
    private List<CareListRow> Pad(Team team, IReadOnlyList<CareListRow> real, int count)
    {
        var today = PrototypeData.Today;
        var teamIndex = Math.Max(0, PrototypeData.Teams.FindIndex(t => t.Key == team.Key));
        var rng = new Random(7919 * (teamIndex + 1) + count);
        var rules = PrototypeData.Rules.Where(r => r.TeamKey == team.Key).ToList();
        var caregivers = team.CaregiverIds;
        var longest = PrototypeSettings.TimelineMonthChoices.Max();
        var list = new List<CareListRow>();

        // Elders: top each Elder up to HouseholdsPerElder, one Elder after another.
        var owners = new List<int>();
        if (team.Key == "elders")
        {
            foreach (var c in caregivers)
            {
                var has = real.Count(r => r.StandingCaregiverId == c);
                for (var k = has; k < HouseholdsPerElder; k++) owners.Add(c);
            }
            for (var k = 0; k < UnassignedElderHouseholds; k++) owners.Add(0);
        }

        for (var n = 0; n < count; n++)
        {
            var id = InventedPeople.IdFor(teamIndex, n);
            var head = InventedPeople.PersonFor(id);

            // 1 in 16 a Need, 5 Overdue, 5 Due soon, 5 Current.
            var slot = n % 16;
            var elders = team.Key == "elders";
            var rule = (slot == 0 && !elders) || rules.Count == 0 ? null : rules[rng.Next(rules.Count)];
            var isHousehold = rule is null ? team.Key == "elders" : rule.Unit == "Household";
            var visitees = isHousehold ? new List<int> { id, id + 1 } : new List<int> { id };
            int? standing = elders ? (n < owners.Count ? (owners[n] == 0 ? null : owners[n]) : caregivers[n % caregivers.Length]) : null;
            var waiting = elders && standing is null;

            DateOnly? last = null;
            int? lastBy = null;
            string? needText = null;
            DateOnly? needRaised = null;
            var circumstances = new List<PersonCircumstance>();
            var history = new List<Connection>();

            if (rule is null)
            {
                needText = NeedTexts[rng.Next(NeedTexts.Length)];
                needRaised = today.AddDays(-(1 + rng.Next(14)));
            }
            else
            {
                var interval = rule.IntervalDays;
                var window = Math.Min(30, Math.Max(2, interval / 4));
                // Elders: about 1 in 10 Overdue, 1 in 10 Due soon, the rest spread across the year.
                var daysAgo = elders ? (n % 10 == 3 ? interval + 1 + rng.Next(120)
                        : n % 10 == 7 ? interval - rng.Next(window + 1)
                        : 1 + rng.Next(Math.Max(1, interval - window - 1)))
                    : slot <= 5 ? interval + 1 + rng.Next(Math.Max(2, interval * 6 / 5))
                    : slot <= 10 ? interval - rng.Next(window + 1)
                    : 1 + rng.Next(Math.Max(1, interval - window - 1));
                last = today.AddDays(-daysAgo);
                lastBy = standing ?? caregivers[rng.Next(caregivers.Length)];

                var floor = today.AddMonths(-longest);
                if (rule.Circumstance is { } names)
                {
                    var options = names.Split(", ");
                    var name = options[rng.Next(options.Length)];
                    var type = PrototypeData.CircumstanceTypes.FirstOrDefault(t => t.Name == name);
                    var temporary = type is not null && type.Temporary;
                    var since = temporary ? today.AddDays(-(daysAgo + 3 + rng.Next(40))) : today.AddDays(-(400 + rng.Next(1100)));
                    DateOnly? review = temporary ? since.AddDays(type!.ReviewDays) : null;
                    circumstances.Add(new PersonCircumstance(id, name, since, review));
                    if (since > floor) floor = since;
                }

                history = InventHistory(rng, id, rule, team, visitees.ToArray(), last.Value, lastBy.Value, standing, floor);
            }

            int? assigned = null, suggested = null;
            string? reason = null;
            if (standing is { } s)
            {
                assigned = s;
            }
            else if (waiting)
            {
                // No Elder yet: nobody assigned, nothing suggested.
            }
            else if (rng.NextDouble() < (team.Key == "pastor" ? 0.6 : 0.35))
            {
                assigned = caregivers[rng.Next(caregivers.Length)];
            }
            else if (rng.Next(6) != 0)
            {
                var keepSame = lastBy is not null && rule is not null && (rule.Continuity == "Same Caregiver" || rule.Continuity == "Small set");
                suggested = keepSame ? lastBy : caregivers[rng.Next(caregivers.Length)];
                var reasons = suggested == lastBy
                    ? new[] { $"went last time; {head.FirstName} prefers a familiar face", $"has visited {head.FirstName} before" }
                    : new[] { "lightest load this month", $"has not visited {head.FirstName} yet", "lives nearby", $"knows the {head.LastName} household" };
                reason = reasons[rng.Next(reasons.Length)];
            }

            var standIn = real.FirstOrDefault(r => r.Rule?.Id == rule?.Id) ?? real.FirstOrDefault();

            list.Add(new CareListRow(
                id: id,
                teamKey: team.Key,
                rule: rule,
                personId: id,
                isHousehold: isHousehold,
                visiteeIds: visitees,
                needText: needText,
                needRaised: needRaised,
                lastDate: last,
                lastCaregiverId: lastBy,
                assignedId: assigned,
                suggestedId: suggested,
                suggestionReason: reason,
                standingCaregiverId: standing,
                circumstances: circumstances,
                history: history,
                href: standIn?.Href ?? "/people",
                months: Months));
        }
        return list;
    }

    // Completed Connections back from the last one, about one Interval apart, with the odd attempt and some Mood.
    private static List<Connection> InventHistory(Random rng, int rowId, Rule rule, Team team, int[] visitees, DateOnly last, int lastBy, int? standing, DateOnly floor)
    {
        var caregivers = team.CaregiverIds;
        var partner = caregivers[(Array.IndexOf(caregivers, lastBy) + 1) % caregivers.Length];
        var list = new List<Connection>();
        var cid = rowId * 1000;
        var date = last;
        var by = lastBy;
        var k = 0;
        while (date >= floor && k < 400)
        {
            var kind = rule.Kind == "Card or Call" ? (k % 2 == 0 ? "Call" : "Card") : rule.Kind;
            int? arrival = null, departure = null;
            if (PrototypeData.MoodKinds.Contains(kind) && rng.Next(3) != 0)
            {
                arrival = rng.Next(2, 5);
                departure = Math.Clamp(arrival.Value + rng.Next(0, 3) - (rng.Next(6) == 0 ? 1 : 0), 1, 5);
            }
            list.Add(new Connection(++cid, date, by, visitees, kind, rule.Reason, "Completed", arrival, departure, team.Key));

            if (k > 0 && rng.Next(7) == 0)
            {
                var outcome = rng.Next(3) == 0 ? "Declined" : "Attempted";
                list.Add(new Connection(++cid, date.AddDays(-rng.Next(2, 6)), by, visitees, kind, rule.Reason, outcome, null, null, team.Key));
            }

            date = date.AddDays(-(int)(rule.IntervalDays * (0.85 + rng.NextDouble() * 0.4)));
            k++;
            by = rule.Continuity switch
            {
                "Same Caregiver" => standing ?? lastBy,
                "Small set" => k % 2 == 0 ? lastBy : partner,
                _ => caregivers[rng.Next(caregivers.Length)],
            };
        }
        return list.OrderByDescending(c => c.Date).ToList();
    }
}

public record CaregiverLoad(Person Caregiver, int Assigned, int Suggested)
{
    public int Total => Assigned + Suggested;
}

// NotAssigned: Need, Overdue and Due soon rows with no Caregiver going yet.
public record TeamCounts(int Needs, int Overdue, int DueSoon, int Current, int NotAssigned)
{
    public int Total => Needs + Overdue + DueSoon + Current;
}

public class CareListRow
{
    private readonly List<Connection> history;
    private readonly Func<int> months;

    public CareListRow(CareRow source, Func<int>? months = null)
    {
        Id = source.Id;
        TeamKey = source.TeamKey;
        Rule = source.Rule;
        PersonId = source.PersonId;
        IsHousehold = source.IsHousehold;
        VisiteeIds = source.VisiteeIds.ToList();
        NeedText = source.NeedText;
        NeedRaised = source.NeedRaised;
        LastDate = source.LastDate;
        LastCaregiverId = source.LastCaregiverId;
        AssignedId = source.AssignedId;
        SuggestedId = source.SuggestedId;
        SuggestionReason = source.SuggestionReason;
        StandingCaregiverId = PrototypeData.StandingAssignments
            .FirstOrDefault(s => s.HouseholdId == source.Household.Id && source.TeamKey == "elders")?.CaregiverId;
        Circumstances = source.Circumstances.ToList();
        Href = $"/people/{source.PersonId}";
        this.months = months ?? (() => 12);
        var since = PrototypeData.Today.AddMonths(-PrototypeSettings.TimelineMonthChoices.Max());
        history = PrototypeData.Connections
            .Where(c => c.Date >= since && c.VisiteeIds.Intersect(VisiteeIds).Any())
            .OrderByDescending(c => c.Date)
            .ToList();
    }

    // An invented row (padding, Settings "Prototype only").
    public CareListRow(int id, string teamKey, Rule? rule, int personId, bool isHousehold, IReadOnlyList<int> visiteeIds,
        string? needText, DateOnly? needRaised, DateOnly? lastDate, int? lastCaregiverId, int? assignedId, int? suggestedId,
        string? suggestionReason, int? standingCaregiverId, IReadOnlyList<PersonCircumstance> circumstances,
        List<Connection> history, string href, Func<int> months)
    {
        Id = id;
        TeamKey = teamKey;
        Rule = rule;
        PersonId = personId;
        IsHousehold = isHousehold;
        VisiteeIds = visiteeIds;
        NeedText = needText;
        NeedRaised = needRaised;
        LastDate = lastDate;
        LastCaregiverId = lastCaregiverId;
        AssignedId = assignedId;
        SuggestedId = suggestedId;
        SuggestionReason = suggestionReason;
        StandingCaregiverId = standingCaregiverId;
        Circumstances = circumstances;
        Href = href;
        IsInvented = true;
        this.history = history;
        this.months = months;
    }

    // Who.
    public int Id { get; }
    public bool IsInvented { get; }
    public string TeamKey { get; }
    public Team Team => PrototypeData.TeamByKey(TeamKey);
    public int PersonId { get; }
    public bool IsHousehold { get; }
    public Person Person => PrototypeData.PersonById(PersonId);
    public Household Household => PrototypeData.HouseholdById(Person.HouseholdId);
    public string Who => IsHousehold ? $"The {Household.Name} household" : Person.FullName;
    // "/people/{PersonId}"; an invented row points at a real Person of the same Team and Rule instead.
    public string Href { get; }
    public IReadOnlyList<int> VisiteeIds { get; }

    // Why: a Rule, or a Need.
    public Rule? Rule { get; }
    public string? NeedText { get; }
    public DateOnly? NeedRaised { get; }
    public bool NeedClosed { get; set; }
    public bool IsNeed => NeedText is not null && !NeedClosed;
    public string RuleName => Rule?.ShortName ?? NeedText ?? "";
    public string RuleSentence => Rule?.Sentence ?? $"Need: {NeedText}";
    public IReadOnlyList<PersonCircumstance> Circumstances { get; }

    // State.
    public DateOnly? LastDate { get; set; }
    public int? LastCaregiverId { get; set; }
    public Person? LastCaregiver => LastCaregiverId is { } id ? PrototypeData.PersonById(id) : null;
    public DateOnly Due => LastDate is { } d && Rule is { } r ? d.AddDays(r.IntervalDays) : PrototypeData.Today;
    public int DaysToDue => Due.DayNumber - PrototypeData.Today.DayNumber;
    private int DueSoonWindow => Math.Min(30, Math.Max(2, (Rule?.IntervalDays ?? 7) / 4));

    public CareState State =>
        IsNeed ? CareState.Overdue
        : Rule is null ? CareState.Current
        : DaysToDue < 0 ? CareState.Overdue
        : DaysToDue <= DueSoonWindow ? CareState.DueSoon
        : CareState.Current;

    // "Need", "Overdue", "Due soon" or "Current".
    public string StateWord => IsNeed ? "Need" : State switch
    {
        CareState.Overdue => "Overdue",
        CareState.DueSoon => "Due soon",
        _ => "Current",
    };

    // 0 Need, 1 Overdue, 2 Due soon, 3 Current: the Care list order.
    public int Rank => IsNeed ? 0 : State switch
    {
        CareState.Overdue => 1,
        CareState.DueSoon => 2,
        _ => 3,
    };

    // How far past due, as a proportion of the Interval. Negative when not yet due.
    public double Lateness => IsNeed ? 99 : Rule is null ? -1 : -DaysToDue / (double)Rule.IntervalDays;

    // "3 weeks late", "due in 12 days", "visited 2 months ago", "raised 5 days ago".
    public string LatenessText
    {
        get
        {
            if (IsNeed) return $"raised {PrototypeData.Span(PrototypeData.Today.DayNumber - NeedRaised!.Value.DayNumber)} ago";
            if (State == CareState.Overdue) return $"{PrototypeData.Span(-DaysToDue)} late";
            if (State == CareState.DueSoon) return DaysToDue == 0 ? "due today" : $"due in {PrototypeData.Span(DaysToDue)}";
            var verb = PrototypeData.Verb(Rule?.Kind ?? "");
            var ago = PrototypeData.Today.DayNumber - (LastDate ?? PrototypeData.Today).DayNumber;
            return ago == 0 ? $"{verb} today" : $"{verb} {PrototypeData.Span(ago)} ago";
        }
    }

    public bool LoggedToday => LastDate == PrototypeData.Today;

    // Who is going.
    public int? AssignedId { get; set; }
    public Person? Assigned => AssignedId is { } id ? PrototypeData.PersonById(id) : null;
    public int? SuggestedId { get; }
    public Person? Suggested => SuggestedId is { } id ? PrototypeData.PersonById(id) : null;
    public string? SuggestionReason { get; }
    public int? StandingCaregiverId { get; set; }
    public bool IsStanding => StandingCaregiverId is not null;

    // Every Connection with any of the Visitees within the Timeline length (Settings), newest first, any Team.
    // A fresh list on every read: add with AddConnection, not History.Insert.
    public List<Connection> History
    {
        get
        {
            var since = PrototypeData.Today.AddMonths(-months());
            return history.Where(c => c.Date >= since).ToList();
        }
    }

    public void AddConnection(Connection connection) => history.Insert(0, connection);
}
