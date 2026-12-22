using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Timelines;

/// <summary>A set resolved: its heading and the Persons in it, in identifier order, each once.</summary>
/// <param name="Label">What the heading over the table says.</param>
/// <param name="PersonIds">The Persons the caller may look at in this set.</param>
public sealed record ResolvedTimelineSet(string Label, IReadOnlyList<int> PersonIds);

/// <summary>A name from the database with its identifier, in the order the church put it.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name.</param>
public sealed record TimelineSetName(int Id, string Name);

/// <summary>A Circumstance type as the resolver needs it.</summary>
/// <param name="Id">The type's identifier.</param>
/// <param name="Name">The type's name.</param>
/// <param name="IsSensitive">Whether the type is marked Sensitive.</param>
public sealed record TimelineCircumstanceTypeName(int Id, string Name, bool IsSensitive);

/// <summary>
/// Turns a <see cref="TimelineSet"/> into the Persons in it and the heading that names it, for one caller and one day.
/// Everything is loaded once, by <see cref="ILoadTimelineSetResolverProcessor"/>, so a page that asks for every set
/// pays for one read.
/// </summary>
/// <remarks>
/// The Persons come from <see cref="TimelineSetMembers"/>. This class adds the names and the caller's privacy: a
/// Circumstance type's set holds only the Persons whose Circumstance the caller may see by name, and a type the caller may
/// not name at all resolves to nothing, so choosing one is never a way to learn that a Sensitive Circumstance exists.
/// </remarks>
public sealed class TimelineSetResolver
{
    private readonly CareSnapshot snapshot;
    private readonly DateOnly today;
    private readonly FieldAccessScope scope;
    private readonly int? callerPersonId;
    private readonly Dictionary<int, string> teamNames;
    private readonly Dictionary<int, string> householdNames;
    private readonly Dictionary<int, string> personNames;
    private readonly Dictionary<int, TimelineCircumstanceTypeName> types;

    /// <summary>Makes the resolver over what was loaded.</summary>
    /// <param name="snapshot">The church's data for the rules module.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="scope">The caller's field privacy for the screen.</param>
    /// <param name="callerPersonId">The Person the caller's Login is linked to, or <see langword="null"/>.</param>
    /// <param name="teams">The Teams, in the church's order.</param>
    /// <param name="households">The Households, in name order.</param>
    /// <param name="personNames">Every Person's display name by identifier.</param>
    /// <param name="circumstanceTypes">The Circumstance types, in the church's order.</param>
    public TimelineSetResolver(
        CareSnapshot snapshot,
        DateOnly today,
        FieldAccessScope scope,
        int? callerPersonId,
        IReadOnlyList<TimelineSetName> teams,
        IReadOnlyList<TimelineSetName> households,
        IReadOnlyDictionary<int, string> personNames,
        IReadOnlyList<TimelineCircumstanceTypeName> circumstanceTypes)
    {
        this.snapshot = snapshot;
        this.today = today;
        this.scope = scope;
        this.callerPersonId = callerPersonId;
        Teams = teams;
        Households = households;
        CircumstanceTypes = circumstanceTypes;
        teamNames = teams.ToDictionary(t => t.Id, t => t.Name);
        householdNames = households.ToDictionary(h => h.Id, h => h.Name);
        this.personNames = personNames.ToDictionary(p => p.Key, p => p.Value);
        types = circumstanceTypes.ToDictionary(t => t.Id);
    }

    /// <summary>The caller's field privacy for the screen, which the Service that draws the rows passes what it loaded through.</summary>
    public FieldAccessScope Scope => scope;

    /// <summary>The day the resolver treats as today.</summary>
    public DateOnly Today => today;

    /// <summary>The Teams, in the church's order.</summary>
    public IReadOnlyList<TimelineSetName> Teams { get; }

    /// <summary>The Households that have at least one member, in name order.</summary>
    public IReadOnlyList<TimelineSetName> Households { get; }

    /// <summary>The Circumstance types, in the church's order, whether or not the caller may name them.</summary>
    public IReadOnlyList<TimelineCircumstanceTypeName> CircumstanceTypes { get; }

    /// <summary>The Caregivers who hold Standing assignments, other than the caller, in name order.</summary>
    public IReadOnlyList<TimelineSetName> OtherCaregiversHoldingStanding() =>
        TimelineSetMembers.CaregiversHoldingStanding(snapshot)
            .Where(id => id != callerPersonId && personNames.ContainsKey(id))
            .Select(id => new TimelineSetName(id, personNames[id]))
            .OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Whether the caller holds Standing assignments of their own, which makes "My Households" a set.</summary>
    public bool CallerHoldsStanding =>
        callerPersonId is { } id && TimelineSetMembers.CaregiversHoldingStanding(snapshot).Contains(id);

    /// <summary>The caller's own Standing assignments as a set, or <see langword="null"/> when they hold none.</summary>
    public TimelineSet? MyHouseholds => CallerHoldsStanding ? TimelineSet.OfCaregiverStanding(callerPersonId!.Value) : null;

    /// <summary>
    /// Whether the caller may see Mood for at least one Person in the church. For a Coordinator whose Role may not, the
    /// answer is whether the Team Coordinator column lets them, for any Person on their Teams.
    /// </summary>
    public bool MoodMayBeSeen => scope.For(TimelineSetMembers.Everyone(snapshot)).CanSee(BuiltInField.Mood);

    /// <summary>Resolves a set.</summary>
    /// <param name="set">The set.</param>
    /// <returns>Its heading and Persons, or <see langword="null"/> when what it is made from does not exist or may not be named by the caller.</returns>
    public ResolvedTimelineSet? Resolve(TimelineSet set) => set.Kind switch
    {
        TimelineSetKind.Everyone => new ResolvedTimelineSet("Everyone", TimelineSetMembers.Everyone(snapshot)),
        TimelineSetKind.Team when set.Id is { } id && teamNames.TryGetValue(id, out var name) =>
            new ResolvedTimelineSet($"{name}'s Persons", TimelineSetMembers.OfTeam(snapshot, id, today)),
        TimelineSetKind.Household when set.Id is { } id && householdNames.TryGetValue(id, out var name) =>
            new ResolvedTimelineSet($"The {name} household", TimelineSetMembers.OfHousehold(snapshot, id)),
        TimelineSetKind.CaregiverStanding when set.Id is { } id && personNames.TryGetValue(id, out var name) =>
            new ResolvedTimelineSet(id == callerPersonId ? "My Households" : $"{name}'s Standing assignments", TimelineSetMembers.OfCaregiverStanding(snapshot, id)),
        TimelineSetKind.CircumstanceType when set.Id is { } id && types.TryGetValue(id, out var type) => ResolveCircumstanceType(type),
        _ => null,
    };

    private ResolvedTimelineSet? ResolveCircumstanceType(TimelineCircumstanceTypeName type)
    {
        // Only the Persons for whom the caller may read the Circumstance by its real name are in the set, decided per Person.
        var visible = TimelineSetMembers.OfCircumstanceType(snapshot, type.Id, today)
            .Where(id => scope.For(id).Circumstance(type.Id, type.Name, type.IsSensitive) is { IsReplacement: false })
            .ToList();
        var nameable = scope.ForRoleAlone().Circumstance(type.Id, type.Name, type.IsSensitive) is { IsReplacement: false };
        return nameable || visible.Count > 0 ? new ResolvedTimelineSet(type.Name, visible) : null;
    }
}
