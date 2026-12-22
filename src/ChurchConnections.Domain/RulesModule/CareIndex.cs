using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Lookups over a <see cref="CareSnapshot"/>, built once per call so the module's functions do not search lists. Not
/// part of the module's public surface: it exists so every function answers from the same definitions.
/// </summary>
internal sealed class CareIndex
{
    public CareIndex(CareSnapshot snapshot)
    {
        Snapshot = snapshot;
        PersonsById = snapshot.Persons.ToDictionary(p => p.Id);
        PersonsByHousehold = snapshot.Persons.Where(p => !p.IsDeleted).ToLookup(p => p.HouseholdId);
        CircumstancesByPerson = snapshot.Circumstances.ToLookup(c => c.PersonId);
        ActiveStatusIds = snapshot.MembershipStatuses.Where(s => s.CountsAsActive).Select(s => s.Id).ToHashSet();
        TeamsById = snapshot.Teams.ToDictionary(t => t.Id);
        CompletedConnections = snapshot.Connections
            .Where(c => c.Outcome == Outcome.Completed && !c.IsDeleted)
            .OrderBy(c => c.Date).ThenBy(c => c.Id)
            .ToList();
    }

    public CareSnapshot Snapshot { get; }

    /// <summary>Every Person, deleted ones included, so a Connection's Visitee can still be placed in a Household.</summary>
    public Dictionary<int, PersonInput> PersonsById { get; }

    /// <summary>The Persons of each Household who are not deleted.</summary>
    public ILookup<int, PersonInput> PersonsByHousehold { get; }

    public ILookup<int, CircumstanceInput> CircumstancesByPerson { get; }

    public HashSet<int> ActiveStatusIds { get; }

    public Dictionary<int, TeamInput> TeamsById { get; }

    /// <summary>Completed Connections that are not deleted, oldest first, ties by identifier.</summary>
    public List<ConnectionInput> CompletedConnections { get; }

    /// <summary>The Household a Person belongs to, or <see langword="null"/> for a Person the snapshot does not know.</summary>
    public int? HouseholdOf(int personId) => PersonsById.TryGetValue(personId, out var person) ? person.HouseholdId : null;

    /// <summary>Whether a Circumstance is in force on a day. It ends at the end of its end date, and a review date does not end it.</summary>
    public static bool InForce(CircumstanceInput circumstance, DateOnly day) =>
        circumstance.StartDate <= day && (circumstance.EndDate is null || day <= circumstance.EndDate);

    /// <summary>Whether a Connection involves a Person or Household, by its Visitees.</summary>
    public bool Involves(ConnectionInput connection, CareSubject subject) => subject.Unit == Unit.Person
        ? connection.VisiteeIds.Contains(subject.Id)
        : connection.VisiteeIds.Any(id => HouseholdOf(id) == subject.Id);
}
