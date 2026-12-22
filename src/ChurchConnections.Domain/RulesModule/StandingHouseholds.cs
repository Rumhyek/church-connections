using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>One Household a Standing Team's Rules cover, with who holds it and when it was last visited.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="CaregiverId">The Caregiver who holds it, or <see langword="null"/> when it has no Caregiver yet.</param>
/// <param name="LastConnectionDate">The day of the latest Connection that counted toward any of the Team's Rules for it, or <see langword="null"/> when none has.</param>
public sealed record StandingHouseholdRow(int HouseholdId, int? CaregiverId, DateOnly? LastConnectionDate);

/// <summary>
/// The Households of a Standing Team, for the page where its Coordinator decides who visits each. Pure. A Household is
/// listed once however many of the Team's Rules cover it, and has one Caregiver for the Team, which holds under every
/// Rule. "No Caregiver yet" is the absence of a Standing assignment: it is worked out here, never stored.
/// </summary>
/// <remarks>
/// A Standing Team reads its Standing assignments and a Committee Team ignores them, which is the whole of "kept but not
/// used" when a Team changes type: nothing here, or in <see cref="TeamCare"/>, depends on a Standing assignment of a
/// Team that is not Standing. Built on <see cref="TeamCare"/>, so who holds a row is the same answer My visits gives.
/// </remarks>
public static class StandingHouseholds
{
    /// <summary>Reads a Standing Team's Households.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="teamId">The Team.</param>
    /// <returns>A row for each Household a Rule of the Team covers, in Household identifier order. Empty for a Team that is not Standing.</returns>
    public static IReadOnlyList<StandingHouseholdRow> Read(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today, int teamId)
    {
        var index = new CareIndex(snapshot);
        if (index.TeamsById.GetValueOrDefault(teamId)?.Type != TeamType.Standing)
        {
            return [];
        }

        var rows = TeamCare.Build(index, fineTuning, today, teamId).Rows.Where(r => r.Rank != CareRank.Need);
        var households = new SortedDictionary<int, DateOnly?>();
        foreach (var row in rows)
        {
            var householdId = row.Subject.Unit == Unit.Household ? row.Subject.Id : index.HouseholdOf(row.Subject.Id);
            if (householdId is not { } id)
            {
                continue;
            }

            households.TryGetValue(id, out var known);
            households[id] = Latest(known, row.State?.Last?.Date);
        }

        return households.Select(h => new StandingHouseholdRow(h.Key, TeamCare.HolderOfHousehold(index, teamId, h.Key), h.Value)).ToList();
    }

    private static DateOnly? Latest(DateOnly? first, DateOnly? second) => first is null ? second : second is null ? first : first > second ? first : second;
}
