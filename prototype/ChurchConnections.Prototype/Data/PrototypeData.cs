using System.Globalization;

namespace ChurchConnections.Prototype.Data;

// PROTOTYPE: invented, in-memory data. Every name is fictional.

public enum CareState { Current, DueSoon, Overdue }

public record Household(int Id, string Name, string Address);

public record Person(int Id, string FirstName, string LastName, int HouseholdId, string Membership, int Age)
{
    public string FullName => $"{FirstName} {LastName}";
    public string ShortName => $"{FirstName[0]}. {LastName}";
    public string Initials => $"{FirstName[0]}{LastName[0]}";
    public bool IsChild => Membership == "Child";
    public string? Phone => Age < 16 ? null : $"555-01{Id % 100:D2}";
    public string? Email => Age < 16 || Age > 85 ? null : $"{FirstName.ToLowerInvariant()}.{LastName.ToLowerInvariant()[0]}@example.org";
}

public record Team(string Key, string Name, int CoordinatorId, int[] CaregiverIds);

public record CircumstanceType(string Name, bool Temporary, bool Sensitive, int ReviewDays);

public record PersonCircumstance(int PersonId, string Name, DateOnly Since, DateOnly? Review)
{
    public bool UpForReview => Review is { } r && r <= PrototypeData.Today.AddDays(7);
}

public record Rule(int Id, string TeamKey, string ShortName, string Sentence, string Unit, string Covers, string? Circumstance, string Kind, string Reason, string Continuity, int IntervalDays, string IntervalText);

public record StandingAssignment(int CaregiverId, int HouseholdId);

public record Connection(int Id, DateOnly Date, int CaregiverId, int[] VisiteeIds, string Kind, string Reason, string Outcome, int? Arrival, int? Departure, string TeamKey);

public record Login(int PersonId, string Role, DateOnly LastSeen);

public record ImportRun(DateOnly Date, int New, int Changed, int NoLongerPresent);

public record InsightGroup(string Label, int Connections, double Lift, double[] Trend);

public record InsightSet(InsightGroup[] Continuity, InsightGroup[] Interval, int[] CoveragePercent, int[] Uncovered);

public record CareRow(int Id, string TeamKey, int RuleId, int PersonId, bool IsHousehold, DateOnly? LastDate, int? LastCaregiverId, int? AssignedId, int? SuggestedId, string? SuggestionReason, string? NeedText = null, DateOnly? NeedRaised = null)
{
    public bool IsNeed => NeedText is not null;
    public Rule? Rule => PrototypeData.Rules.FirstOrDefault(r => r.Id == RuleId);
    public Person Person => PrototypeData.PersonById(PersonId);
    public Household Household => PrototypeData.HouseholdById(Person.HouseholdId);
    public Team Team => PrototypeData.TeamByKey(TeamKey);
    public string Who => IsHousehold ? $"The {Household.Name} household" : Person.FullName;
    public DateOnly Due => LastDate is { } d && Rule is { } r ? d.AddDays(r.IntervalDays) : PrototypeData.Today;
    public int DaysToDue => Due.DayNumber - PrototypeData.Today.DayNumber;
    private int DueSoonWindow => Math.Min(30, Math.Max(2, (Rule?.IntervalDays ?? 7) / 4));

    public CareState State =>
        IsNeed || DaysToDue < 0 ? CareState.Overdue
        : DaysToDue <= DueSoonWindow ? CareState.DueSoon
        : CareState.Current;

    public double Lateness => IsNeed ? 99 : -DaysToDue / (double)Rule!.IntervalDays;

    public string StateText
    {
        get
        {
            if (IsNeed) return $"raised {PrototypeData.Span(PrototypeData.Today.DayNumber - NeedRaised!.Value.DayNumber)} ago";
            return State switch
            {
                CareState.Overdue => $"{PrototypeData.Span(-DaysToDue)} late",
                CareState.DueSoon => DaysToDue == 0 ? "due today" : $"due in {PrototypeData.Span(DaysToDue)}",
                _ => $"{PrototypeData.Verb(Rule!.Kind)} {PrototypeData.Span(PrototypeData.Today.DayNumber - LastDate!.Value.DayNumber)} ago",
            };
        }
    }

    public IEnumerable<int> VisiteeIds => IsHousehold
        ? PrototypeData.People.Where(p => p.HouseholdId == Person.HouseholdId).Select(p => p.Id)
        : [PersonId];

    public IEnumerable<PersonCircumstance> Circumstances =>
        PrototypeData.Circumstances.Where(c => VisiteeIds.Contains(c.PersonId));
}

public static class PrototypeData
{
    public static readonly DateOnly Today = new(2026, 12, 20);
    public const int CurrentUserId = 12;
    public const string Period = "December 2026";

    public static readonly string[] MembershipStatuses = ["Member", "Regular attender", "Child", "Inactive", "Moved away", "Deceased"];
    public static readonly string[] ActiveStatuses = ["Member", "Regular attender", "Child"];
    public static readonly string[] Kinds = ["Visit", "Call", "Card", "Message"];
    public static readonly string[] Reasons = ["Elder visit", "We Care", "Hospital", "Bereavement", "New baby", "Communion", "New member", "Need"];
    public static readonly string[] SensitiveReasons = ["Bereavement"];
    public static readonly string[] Outcomes = ["Completed", "Attempted", "Declined"];
    public static readonly string[] MoodAnchors = ["Distressed", "Low", "Neutral", "Content", "Joyful"];
    public static readonly string[] MoodKinds = ["Visit", "Call"];
    public static readonly string[] Roles = ["Admin", "Coordinator", "Viewer", "Elder (custom)"];

    public static readonly List<CircumstanceType> CircumstanceTypes =
    [
        new("Home bound", false, false, 0),
        new("In hospital", true, false, 14),
        new("Recovering from surgery", true, false, 30),
        new("New baby", true, false, 90),
        new("Grieving", true, true, 60),
    ];

    public static readonly List<Household> Households =
    [
        new(1, "Pellworth", "14 Larch Row"),
        new(2, "Okonkwo-Bright", "203 Ferncliff Avenue"),
        new(3, "Brandvold", "7 Millpond Lane"),
        new(4, "Lindqvar", "58 Copperbeech Road"),
        new(5, "Marchetto", "31 Orchard Hill"),
        new(6, "Abernath", "4 Wrenfield Court, Apt 2"),
        new(7, "Ashdown", "112 Saltmarsh Drive"),
        new(8, "Fairweather", "19 Tansy Street"),
        new(9, "Nakamori", "88 Juniper Close"),
        new(10, "Quillfeather", "2 Bellweather Gardens"),
        new(11, "Delacroix-Moss", "41 Thornapple Way"),
        new(12, "Haverbrook", "160 Kestrel Ridge"),
        new(13, "Penhallow", "9 Gorse Lane"),
        new(14, "Vasquez-Rook", "75 Sparrowgate"),
        new(15, "Thistlewood", "3 Glebe Cottages"),
        new(16, "Oyelaran", "27 Hollyhock Mews"),
        new(17, "Gristmill", "66 Weavers Row"),
        new(18, "Sorensby", "12 Tidewater Lane"),
        new(19, "Cobblestone", "Larkspur House, Room 14"),
        new(20, "Bramblecote", "230 Hazelmere Road"),
        new(21, "Kettleby", "No current address"),
        new(22, "Mwangi-Ford", "5 Quarry Bank"),
    ];

    public static readonly List<Person> People =
    [
        new(1, "Dorothy", "Pellworth", 1, "Member", 88),
        new(2, "Samuel", "Okonkwo-Bright", 2, "Member", 46),
        new(3, "Grace", "Okonkwo-Bright", 2, "Member", 44),
        new(4, "Tobi", "Okonkwo-Bright", 2, "Child", 12),
        new(5, "Ada", "Okonkwo-Bright", 2, "Child", 9),
        new(6, "Walter", "Brandvold", 3, "Member", 91),
        new(7, "Rosalind", "Lindqvar", 4, "Member", 67),
        new(8, "Henrik", "Lindqvar", 4, "Member", 70),
        new(9, "Teodoro", "Marchetto", 5, "Member", 62),
        new(10, "Lucia", "Marchetto", 5, "Member", 60),
        new(11, "Joan", "Abernath", 6, "Member", 73),
        new(12, "Ruth", "Ashdown", 7, "Member", 58),
        new(13, "Philip", "Ashdown", 7, "Member", 61),
        new(14, "Mabel", "Fairweather", 8, "Member", 84),
        new(15, "Clement", "Fairweather", 8, "Member", 86),
        new(16, "Kenji", "Nakamori", 9, "Member", 34),
        new(17, "Emi", "Nakamori", 9, "Member", 32),
        new(18, "Hana", "Nakamori", 9, "Child", 0),
        new(19, "Agnes", "Quillfeather", 10, "Member", 93),
        new(20, "Bernard", "Delacroix-Moss", 11, "Member", 66),
        new(21, "Yvette", "Delacroix-Moss", 11, "Member", 64),
        new(22, "Thomas", "Haverbrook", 12, "Member", 41),
        new(23, "Miriam", "Haverbrook", 12, "Member", 39),
        new(24, "Jonah", "Haverbrook", 12, "Child", 7),
        new(25, "Esther", "Penhallow", 13, "Member", 89),
        new(26, "Marisol", "Vasquez-Rook", 14, "Member", 52),
        new(27, "Diego", "Vasquez-Rook", 14, "Member", 55),
        new(28, "Nathaniel", "Thistlewood", 15, "Member", 50),
        new(29, "Clara", "Thistlewood", 15, "Member", 48),
        new(30, "Funmilayo", "Oyelaran", 16, "Regular attender", 71),
        new(31, "Harold", "Gristmill", 17, "Member", 69),
        new(32, "Ivy", "Gristmill", 17, "Member", 68),
        new(33, "Leif", "Sorensby", 18, "Member", 59),
        new(34, "Ingrid", "Sorensby", 18, "Member", 57),
        new(35, "Winifred", "Cobblestone", 19, "Inactive", 90),
        new(36, "Arthur", "Bramblecote", 20, "Member", 38),
        new(37, "June", "Bramblecote", 20, "Member", 37),
        new(38, "Pip", "Bramblecote", 20, "Child", 4),
        new(39, "Opal", "Kettleby", 21, "Moved away", 45),
        new(40, "Daniel", "Mwangi-Ford", 22, "Regular attender", 29),
        new(41, "Esi", "Mwangi-Ford", 22, "Regular attender", 28),
    ];

    public static readonly List<Team> Teams =
    [
        new("elders", "Elders", 20, [9, 20, 31, 33, 12]),
        new("we-care", "We Care Committee", 12, [7, 11, 12, 26, 32]),
        new("pastor", "Pastor", 28, [28]),
    ];

    public static readonly List<PersonCircumstance> Circumstances =
    [
        new(1, "Home bound", new(2023, 5, 1), null),
        new(6, "Home bound", new(2024, 2, 10), null),
        new(19, "Home bound", new(2022, 11, 15), null),
        new(25, "Home bound", new(2025, 8, 1), null),
        new(14, "In hospital", Today.AddDays(-24), Today.AddDays(-2)),
        new(31, "Recovering from surgery", Today.AddDays(-30), Today.AddDays(2)),
        new(17, "New baby", Today.AddDays(-55), Today.AddDays(12)),
        new(30, "Grieving", Today.AddDays(-40), Today.AddDays(5)),
    ];

    public static readonly List<Rule> Rules =
    [
        new(1, "elders", "Yearly Elder visit", "Every member Household should receive a Visit from the same Caregiver in Elders every year.", "Household", "Member", null, "Visit", "Elder visit", "Same Caregiver", 365, "every year"),
        new(2, "we-care", "Monthly home bound visit", "Every home bound Person should receive a Visit from a small set in We Care Committee every month.", "Person", "Member, Regular attender", "Home bound", "Visit", "We Care", "Small set", 30, "every month"),
        new(3, "we-care", "Weekly hospital visit", "Every Person in hospital or recovering from surgery should receive a Visit from anyone in We Care Committee every week.", "Person", "Member, Regular attender", "In hospital, Recovering from surgery", "Visit", "Hospital", "Any", 7, "every week"),
        new(4, "we-care", "Grief care", "Every grieving Person should receive a Card or Call from someone different each time in We Care Committee every two weeks.", "Person", "Member, Regular attender", "Grieving", "Card or Call", "Bereavement", "Rotate", 14, "every two weeks"),
        new(5, "pastor", "Weekly hospital visit", "Every Person in hospital should receive a Visit from the Pastor every week.", "Person", "Member, Regular attender", "In hospital", "Visit", "Hospital", "Same Caregiver", 7, "every week"),
        new(6, "pastor", "Monthly new baby visit", "Every Household with a new baby should receive a Visit from the Pastor every month.", "Household", "Member, Regular attender", "New baby", "Visit", "New baby", "Same Caregiver", 30, "every month"),
        new(7, "pastor", "Quarterly communion visit", "Every home bound Person should receive a Visit from the Pastor every three months.", "Person", "Member, Regular attender", "Home bound", "Visit", "Communion", "Same Caregiver", 91, "every three months"),
    ];

    public static readonly List<StandingAssignment> StandingAssignments =
    [
        new(9, 1), new(9, 2), new(9, 3), new(9, 12),
        new(20, 4), new(20, 5), new(20, 6),
        new(31, 7), new(31, 8), new(31, 9), new(31, 18),
        new(33, 10), new(33, 11), new(33, 17),
        new(12, 13), new(12, 14), new(12, 15), new(12, 20),
    ];

    public static readonly Dictionary<int, (string Choice, int? Named)> Preferences = new()
    {
        [1] = ("Familiar Caregiver", null),
        [6] = ("Different people", null),
        [25] = ("Named Caregiver", 12),
        [19] = ("Familiar Caregiver", null),
    };

    public static readonly List<Login> Logins =
    [
        new(29, "Admin", Today.AddDays(-1)),
        new(12, "Coordinator", Today),
        new(28, "Coordinator", Today.AddDays(-3)),
        new(20, "Coordinator", Today.AddDays(-9)),
        new(9, "Elder (custom)", Today.AddDays(-16)),
        new(33, "Elder (custom)", Today.AddDays(-40)),
        new(7, "Viewer", Today.AddDays(-5)),
        new(26, "Viewer", Today.AddDays(-22)),
    ];

    public static readonly DateOnly LastImport = Today.AddDays(-79);
    public const int ImportReminderDays = 60;

    public static readonly List<ImportRun> ImportHistory =
    [
        new(Today.AddDays(-79), 2, 7, 1),
        new(Today.AddDays(-171), 0, 4, 0),
        new(Today.AddDays(-262), 5, 11, 2),
        new(Today.AddDays(-355), 41, 0, 0),
    ];

    public static readonly List<(int PersonId, string Reason)> ImportFlags =
    [
        (39, "No longer in the Source system"),
        (35, "Address changed in the Source system"),
        (38, "Birth date changed in the Source system"),
    ];

    public static readonly List<CareRow> CareRows = BuildCareRows();
    public static readonly List<Connection> Connections = BuildConnections();

    // Invented ids (InventedPeople, the padded Care list rows) resolve here too; FindPerson does not, so their Person page stays "No such Person".
    public static Person PersonById(int id) => InventedPeople.Is(id) ? InventedPeople.PersonFor(id) : People.First(p => p.Id == id);
    public static Person? FindPerson(int id) => People.FirstOrDefault(p => p.Id == id);
    public static Household HouseholdById(int id) => InventedPeople.Is(id) ? InventedPeople.HouseholdFor(id) : Households.First(h => h.Id == id);
    // A Team whose Rules all say "the same Caregiver": nobody decides who goes, each Caregiver works their own list.
    // Such a Team gets the "My visits" screen in place of the committee's Care list.
    public static bool IsStandingTeam(Team team)
    {
        var rules = Rules.Where(r => r.TeamKey == team.Key).ToList();
        return rules.Count > 0 && rules.All(r => r.Continuity == "Same Caregiver");
    }

    public static Team TeamByKey(string key) => Teams.FirstOrDefault(t => t.Key == key) ?? Teams[1];
    public static IEnumerable<Person> Members(int householdId) => People.Where(p => p.HouseholdId == householdId);
    public static IEnumerable<Team> TeamsOf(int personId) => Teams.Where(t => t.CaregiverIds.Contains(personId));
    public static IEnumerable<Person> Caregivers => Teams.SelectMany(t => t.CaregiverIds).Distinct().Select(PersonById).OrderBy(p => p.LastName);
    public static IEnumerable<CareRow> RowsFor(string teamKey) => Ordered(CareRows.Where(r => r.TeamKey == teamKey));
    public static IEnumerable<CareRow> RowsCovering(int personId) => Ordered(CareRows.Where(r => r.VisiteeIds.Contains(personId)));
    public static IEnumerable<Connection> ConnectionsWith(int personId) => Connections.Where(c => c.VisiteeIds.Contains(personId)).OrderByDescending(c => c.Date);

    public static IEnumerable<CareRow> Ordered(IEnumerable<CareRow> rows) => rows
        .OrderBy(r => r.IsNeed ? 0 : r.State == CareState.Overdue ? 1 : r.State == CareState.DueSoon ? 2 : 3)
        .ThenByDescending(r => r.Lateness);

    public static IEnumerable<Person> Uncovered => People.Where(p =>
        ActiveStatuses.Contains(p.Membership) && !CareRows.Any(r => !r.IsNeed && r.VisiteeIds.Contains(p.Id)));

    public static IEnumerable<PersonCircumstance> UpForReview => Circumstances.Where(c => c.UpForReview).OrderBy(c => c.Review);

    public static CareState? WorstState(int personId)
    {
        var rows = CareRows.Where(r => !r.IsNeed && r.VisiteeIds.Contains(personId)).ToList();
        return rows.Count == 0 ? null : rows.Max(r => r.State);
    }

    public static Dictionary<string, string> CustomFields(Person p)
    {
        var fields = new Dictionary<string, string> { ["Envelope number"] = (1000 + p.Id * 7).ToString(CultureInfo.InvariantCulture) };
        if (!p.IsChild)
        {
            fields["Joined"] = (2026 - (p.Age / 3) - p.Id % 5).ToString(CultureInfo.InvariantCulture);
            string[] interests = ["Music", "Hospitality", "Prayer chain", "Grounds", "Children's ministry", "Library"];
            fields["Ministry interests"] = interests[p.Id % interests.Length];
        }
        return fields;
    }

    public static string Span(int days)
    {
        days = Math.Abs(days);
        if (days == 1) return "1 day";
        if (days < 14) return $"{days} days";
        if (days < 60) return $"{(int)Math.Round(days / 7.0)} weeks";
        var months = (int)Math.Round(days / 30.4);
        return months >= 18 ? $"{(int)Math.Round(days / 365.0)} years" : $"{months} months";
    }

    public static string Verb(string kind) => kind switch
    {
        "Visit" => "visited",
        "Call" => "called",
        "Card" => "card sent",
        "Card or Call" => "reached",
        _ => "contacted",
    };

    public static string Date(DateOnly d) => d.Year == Today.Year
        ? d.ToString("d MMM", CultureInfo.InvariantCulture)
        : d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    public static string LongDate(DateOnly d) => d.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture);

    public static InsightSet InsightsFor(int ruleId)
    {
        var rng = new Random(ruleId * 31);
        double[] Trend(double start, double drift) => Enumerable.Range(0, 12)
            .Select(i => Math.Clamp(start + drift * i + (rng.NextDouble() - 0.5) * 0.5, 1, 5)).ToArray();
        return new InsightSet(
            [
                new("Same Caregiver", 60 + rng.Next(80), 0.6 + rng.NextDouble() * 0.5, Trend(2.8, 0.07)),
                new("Small set", 30 + rng.Next(50), 0.4 + rng.NextDouble() * 0.4, Trend(2.9, 0.03)),
                new("Rotating", 6 + rng.Next(12), 0.2 + rng.NextDouble() * 0.4, Trend(3.0, -0.01)),
            ],
            [
                new("On time", 70 + rng.Next(60), 0.7 + rng.NextDouble() * 0.3, Trend(3.0, 0.05)),
                new("Up to half an Interval late", 25 + rng.Next(30), 0.4 + rng.NextDouble() * 0.3, Trend(2.8, 0.0)),
                new("More than half an Interval late", 5 + rng.Next(14), 0.2 + rng.NextDouble() * 0.3, Trend(2.6, -0.04)),
            ],
            Enumerable.Range(0, 12).Select(i => 62 + i * 2 + rng.Next(8)).ToArray(),
            Enumerable.Range(0, 12).Select(i => Math.Max(0, 5 - i / 3 + rng.Next(2))).ToArray());
    }

    private static List<CareRow> BuildCareRows()
    {
        var rows = new List<CareRow>();
        int id = 1;
        var t = Today;

        // Elders: one row per member Household, under each Elder's Standing assignments.
        var elderDaysAgo = new Dictionary<int, int>
        {
            [1] = 380, [2] = 120, [3] = 410, [12] = 350, [13] = 300,
            [4] = 40, [5] = 372, [6] = 355, [14] = 200,
            [7] = 90, [8] = 450, [9] = 340, [18] = 15, [20] = 395,
            [10] = 260, [11] = 30, [15] = 357, [17] = 470,
        };
        foreach (var sa in StandingAssignments)
        {
            var head = People.First(p => p.HouseholdId == sa.HouseholdId);
            rows.Add(new(id++, "elders", 1, head.Id, true, t.AddDays(-elderDaysAgo[sa.HouseholdId]), sa.CaregiverId, sa.CaregiverId, null, null));
        }

        // We Care Committee.
        rows.Add(new(id++, "we-care", 2, 1, false, t.AddDays(-51), 7, null, 7, "went last time; Dorothy prefers a familiar face"));
        rows.Add(new(id++, "we-care", 2, 6, false, t.AddDays(-9), 11, 11, null, null));
        rows.Add(new(id++, "we-care", 2, 25, false, t.AddDays(-26), 12, 12, null, null));
        rows.Add(new(id++, "we-care", 2, 19, false, t.AddDays(-33), 32, 12, null, null));
        rows.Add(new(id++, "we-care", 3, 14, false, t.AddDays(-10), 26, null, 11, "lightest load this month"));
        rows.Add(new(id++, "we-care", 3, 31, false, t.AddDays(-4), 32, null, 26, "has not visited Harold yet"));
        rows.Add(new(id++, "we-care", 4, 30, false, t.AddDays(-12), 11, 12, null, null));
        rows.Add(new(id++, "we-care", 0, 35, false, null, null, null, 11, "visited Winifred before her move", "Moved into Larkspur House; asked for a call", t.AddDays(-5)));
        rows.Add(new(id++, "we-care", 0, 22, false, null, null, 12, null, null, "Lost his job last week; Miriam asked for someone to call", t.AddDays(-3)));

        // Pastor.
        rows.Add(new(id++, "pastor", 5, 14, false, t.AddDays(-2), 28, 28, null, null));
        rows.Add(new(id++, "pastor", 6, 16, true, t.AddDays(-25), 28, 28, null, null));
        rows.Add(new(id++, "pastor", 7, 1, false, t.AddDays(-100), 28, 28, null, null));
        rows.Add(new(id++, "pastor", 7, 6, false, t.AddDays(-60), 28, 28, null, null));
        rows.Add(new(id++, "pastor", 7, 25, false, t.AddDays(-85), 28, 28, null, null));
        rows.Add(new(id++, "pastor", 7, 19, false, t.AddDays(-30), 28, 28, null, null));
        rows.Add(new(id++, "pastor", 0, 23, false, null, null, 28, null, null, "Asked to talk about baptism for Jonah", t.AddDays(-6)));

        return rows;
    }

    private static List<Connection> BuildConnections()
    {
        var rng = new Random(20261220);
        var list = new List<Connection>();
        int id = 1;

        foreach (var row in CareRows.Where(r => !r.IsNeed))
        {
            var rule = row.Rule!;
            var team = TeamByKey(row.TeamKey);
            var visitees = row.VisiteeIds.ToArray();
            var floor = Today.AddDays(-560);
            if (rule.Circumstance is { } names)
            {
                var since = Circumstances.Where(c => visitees.Contains(c.PersonId) && names.Contains(c.Name)).Select(c => c.Since).DefaultIfEmpty(floor).Min();
                if (since > floor) floor = since;
            }

            var date = row.LastDate!.Value;
            var caregiver = row.LastCaregiverId!.Value;
            var partner = team.CaregiverIds[(Array.IndexOf(team.CaregiverIds, caregiver) + 1) % team.CaregiverIds.Length];
            int n = 0;
            while (date >= floor)
            {
                var kind = rule.Kind == "Card or Call" ? (n % 2 == 0 ? "Call" : "Card")
                    : rule.Id == 2 && rng.Next(4) == 0 ? "Call"
                    : rule.Kind;
                int? arrival = null, departure = null;
                if (MoodKinds.Contains(kind) && rng.Next(4) != 0)
                {
                    arrival = rng.Next(10) == 0 ? 1 : rng.Next(2, 5);
                    departure = Math.Clamp(arrival.Value + rng.Next(0, 3) - (rng.Next(6) == 0 ? 1 : 0), 1, 5);
                }
                list.Add(new(id++, date, caregiver, visitees, kind, rule.Reason, "Completed", arrival, departure, row.TeamKey));

                if (n > 0 && rng.Next(7) == 0)
                {
                    var outcome = rng.Next(3) == 0 ? "Declined" : "Attempted";
                    list.Add(new(id++, date.AddDays(-rng.Next(2, 6)), caregiver, visitees, kind, rule.Reason, outcome, null, null, row.TeamKey));
                }

                date = date.AddDays(-(int)(rule.IntervalDays * (0.85 + rng.NextDouble() * 0.4)));
                n++;
                caregiver = rule.Continuity switch
                {
                    "Same Caregiver" => row.AssignedId ?? caregiver,
                    "Small set" => n % 2 == 0 ? row.LastCaregiverId!.Value : partner,
                    _ => team.CaregiverIds[rng.Next(team.CaregiverIds.Length)],
                };
            }
        }

        // A few Connections outside any Rule.
        list.Add(new(id++, Today.AddDays(-240), 28, [40, 41], "Visit", "New member", "Completed", 3, 4, "pastor"));
        list.Add(new(id++, Today.AddDays(-70), 11, [35], "Card", "We Care", "Completed", null, null, "we-care"));
        list.Add(new(id++, Today.AddDays(-150), 26, [36, 37, 38], "Message", "New member", "Completed", null, null, "we-care"));

        return list.OrderBy(c => c.Date).ToList();
    }
}
