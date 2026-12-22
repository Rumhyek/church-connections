using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>How much a Caregiver's list asks of them, in numbers. Information, never a target: nothing compares it with what they have done.</summary>
/// <param name="Held">How many Households and Persons are on the list, each counted once however many Rules cover them.</param>
/// <param name="HouseholdCount">How many of those are Households.</param>
/// <param name="PersonCount">How many of those are single Persons.</param>
/// <param name="ConnectionsPerYear">The Connections a year the Rules' Intervals imply, summed over every row under a Rule.</param>
/// <param name="DaysBetween">Roughly how many days between Connections that comes to, rounded to a whole day and at least one.</param>
public sealed record VisitPace(int Held, int HouseholdCount, int PersonCount, double ConnectionsPerYear, int DaysBetween);

/// <summary>One Caregiver's list in a Standing Team, ranked, with its counts and pace.</summary>
/// <param name="CaregiverId">The Caregiver, or <see langword="null"/> for the rows nobody holds yet.</param>
/// <param name="Rows">The rows in list order: Needs, Overdue by Lateness, Due soon by Lateness, then Current by soonest due.</param>
/// <param name="NeedCount">The number of Need rows.</param>
/// <param name="OverdueCount">The number of Overdue rows.</param>
/// <param name="DueSoonCount">The number of Due soon rows.</param>
/// <param name="CurrentCount">The number of Current rows.</param>
/// <param name="Pace">The pace of the rows under a Rule, or <see langword="null"/> when none is.</param>
public sealed record CaregiverVisits(
    int? CaregiverId,
    IReadOnlyList<CareRow> Rows,
    int NeedCount,
    int OverdueCount,
    int DueSoonCount,
    int CurrentCount,
    VisitPace? Pace);

/// <summary>A Standing Team's lists, one per Caregiver.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="Caregivers">Every Caregiver of the Team in the Team's order, with an empty list for one who holds nothing.</param>
/// <param name="NoCaregiver">The rows no Caregiver holds yet, or <see langword="null"/> when there are none.</param>
public sealed record StandingTeamVisits(int TeamId, IReadOnlyList<CaregiverVisits> Caregivers, CaregiverVisits? NoCaregiver);

/// <summary>
/// A Standing Team's rows divided among its Caregivers by their Standing assignments, each list in the order of
/// <see cref="TeamCare"/>, with the pace of each. Pure. The Team's type alone decides that a Team has lists: the Rules'
/// Continuity plays no part. Shared by My visits and the Care sheet's per-Caregiver sheets.
/// </summary>
public static class StandingVisits
{
    /// <summary>Builds a Standing Team's lists.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="teamId">The Team.</param>
    /// <returns>One list for each of the Team's Caregivers, and the rows nobody holds.</returns>
    public static StandingTeamVisits Build(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today, int teamId)
    {
        var index = new CareIndex(snapshot);
        var list = TeamCare.Build(index, fineTuning, today, teamId);
        var intervals = snapshot.Rules.ToDictionary(r => r.Id, r => r.IntervalDays);
        var caregiverIds = index.TeamsById.GetValueOrDefault(teamId)?.CaregiverIds ?? [];

        // TeamCare's order is the rank, and a filter keeps it.
        CaregiverVisits ListOf(int? caregiverId) => Describe(caregiverId, list.Rows.Where(r => r.GoingCaregiverId == caregiverId).ToList(), intervals);

        var caregivers = caregiverIds.Select(id => ListOf(id)).ToList();
        var nobody = ListOf(null);
        return new StandingTeamVisits(teamId, caregivers, nobody.Rows.Count == 0 ? null : nobody);
    }

    /// <summary>
    /// Who holds a Person in a Standing Team: their own Standing assignment, otherwise their Household's. Used for a Need
    /// that has since been closed, which is no longer a row of any list.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="personId">The Person.</param>
    /// <returns>The Caregiver, or <see langword="null"/> when nobody holds them.</returns>
    public static int? CaregiverOfPerson(CareSnapshot snapshot, int teamId, int personId) =>
        TeamCare.StandingFor(new CareIndex(snapshot), teamId, personId).CaregiverId;

    private static CaregiverVisits Describe(int? caregiverId, IReadOnlyList<CareRow> rows, IReadOnlyDictionary<int, int> intervals)
    {
        var ruled = rows.Where(r => r.RuleId is not null).ToList();
        VisitPace? pace = null;
        if (ruled.Count > 0)
        {
            var subjects = ruled.Select(r => r.Subject).Distinct().ToList();
            var perYear = ruled.Sum(r => 365.0 / intervals[r.RuleId!.Value]);
            pace = new VisitPace(
                subjects.Count,
                subjects.Count(s => s.Unit == Unit.Household),
                subjects.Count(s => s.Unit == Unit.Person),
                perYear,
                Math.Max(1, (int)Math.Round(365 / perYear)));
        }

        return new CaregiverVisits(
            caregiverId,
            rows,
            rows.Count(r => r.Rank == CareRank.Need),
            rows.Count(r => r.Rank == CareRank.Overdue),
            rows.Count(r => r.Rank == CareRank.DueSoon),
            rows.Count(r => r.Rank == CareRank.Current),
            pace);
    }
}
