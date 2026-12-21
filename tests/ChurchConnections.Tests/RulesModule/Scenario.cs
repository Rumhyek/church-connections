using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

/// <summary>
/// Builds a small invented church in memory for a rules module test. Defaults are chosen so a test states only what it
/// is about: Membership status 1 is "member" and counts as active, Kind 1 is a visit, Reason 1 is "We Care", Team 1 is a
/// Committee Team.
/// </summary>
public sealed class Scenario
{
    public const int Member = 1;
    public const int Attender = 2;
    public const int MovedAway = 3;
    public const int Visit = 1;
    public const int Card = 2;
    public const int WeCare = 1;
    public const int Illness = 2;
    public const int HomeBound = 1;
    public const int NewMember = 2;

    public static readonly DateOnly Today = new(2026, 12, 20);
    public static readonly DateOnly LongAgo = new(2020, 1, 1);

    private readonly List<RuleInput> rules = [];
    private readonly List<PersonInput> persons = [];
    private readonly List<CircumstanceInput> circumstances = [];
    private readonly List<TeamInput> teams = [];
    private readonly List<ConnectionInput> connections = [];
    private readonly List<NeedInput> needs = [];
    private readonly List<StandingAssignmentInput> standing = [];
    private readonly List<AssignmentInput> assignments = [];
    private readonly List<PreferenceInput> preferences = [];
    private int nextConnection = 1;
    private int nextCircumstance = 1;
    private int nextAssignment = 1;
    private int nextStanding = 1;

    public static DateOnly DaysAgo(int days) => Today.AddDays(-days);

    public Scenario()
    {
        teams.Add(new TeamInput(1, TeamType.Committee, []));
    }

    public Scenario Person(int id, int? household = null, int status = Member, DateOnly? statusSetOn = null, bool deleted = false)
    {
        persons.Add(new PersonInput(id, household ?? id, status, statusSetOn ?? LongAgo, deleted));
        return this;
    }

    public Scenario Rule(
        int id,
        Unit unit = Unit.Person,
        int intervalDays = 30,
        Continuity continuity = Continuity.Any,
        int team = 1,
        DateOnly? tookEffectOn = null,
        int[]? kinds = null,
        int[]? reasons = null,
        int[]? statuses = null,
        int[]? circumstanceTypes = null,
        bool deleted = false)
    {
        rules.Add(new RuleInput(
            id, team, unit, continuity, intervalDays, tookEffectOn ?? LongAgo,
            (kinds ?? [Visit]).ToHashSet(),
            (reasons ?? []).ToHashSet(),
            (statuses ?? [Member]).ToHashSet(),
            (circumstanceTypes ?? []).ToHashSet(),
            deleted));
        return this;
    }

    public Scenario Circumstance(int personId, int type, DateOnly? start = null, DateOnly? review = null, DateOnly? end = null)
    {
        circumstances.Add(new CircumstanceInput(nextCircumstance++, personId, type, start ?? LongAgo, review, end));
        return this;
    }

    public Scenario Team(int id, TeamType type, params int[] caregivers)
    {
        teams.RemoveAll(t => t.Id == id);
        teams.Add(new TeamInput(id, type, caregivers));
        return this;
    }

    public Scenario Connection(
        DateOnly date,
        int caregiver,
        int[] visitees,
        int kind = Visit,
        int reason = WeCare,
        Outcome outcome = Outcome.Completed,
        int team = 1,
        int? need = null,
        bool deleted = false,
        int? id = null)
    {
        connections.Add(new ConnectionInput(id ?? nextConnection++, date, caregiver, kind, reason, outcome, team, need, visitees, deleted));
        return this;
    }

    public Scenario Need(int id, int person, DateOnly? raisedOn = null, DateOnly? closedOn = null, int team = 1, int reason = WeCare)
    {
        needs.Add(new NeedInput(id, person, team, reason, raisedOn ?? Today.AddDays(-3), closedOn));
        return this;
    }

    public Scenario Standing(int caregiver, int? household = null, int? person = null, int team = 1, bool deleted = false)
    {
        standing.Add(new StandingAssignmentInput(nextStanding++, team, caregiver, household, person, deleted));
        return this;
    }

    public Scenario Assignment(int caregiver, int? rule = null, int? person = null, int? household = null, int? need = null, DateOnly? madeOn = null, bool deleted = false)
    {
        assignments.Add(new AssignmentInput(nextAssignment++, caregiver, rule, person, household, need, madeOn ?? Today.AddDays(-1), deleted));
        return this;
    }

    public Scenario Preference(int person, PreferenceKind kind, int? named = null)
    {
        preferences.Add(new PreferenceInput(person, kind, named));
        return this;
    }

    public CareSnapshot Build() => new()
    {
        Rules = rules.ToList(),
        Persons = persons.ToList(),
        MembershipStatuses = [new(Member, true), new(Attender, true), new(MovedAway, false)],
        Circumstances = circumstances.ToList(),
        Teams = teams.ToList(),
        Connections = connections.ToList(),
        Needs = needs.ToList(),
        StandingAssignments = standing.ToList(),
        Assignments = assignments.ToList(),
        Preferences = preferences.ToList(),
    };
}
