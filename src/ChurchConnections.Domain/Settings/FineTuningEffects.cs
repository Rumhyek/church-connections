using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The "what this would do today" line of the Fine tuning form: the rules module is run twice over the same snapshot,
/// once with the church's values and once with the proposed ones, and the counts compared. Pure, and counts only: it names
/// no Person, Household or Caregiver.
/// </summary>
/// <remarks>Used by <see cref="PreviewFineTuningChangeService"/>. Only the two cheap effects have a line (ADR 0011); Insights and Suggestions would need a full run per Rule.</remarks>
public static class FineTuningEffects
{
    private const string FromToday = " This is worked out from today.";

    /// <summary>How many more or fewer Persons and Households would be Due soon today, each in its Rule's Unit.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="current">The church's values.</param>
    /// <param name="proposed">The values with the proposed numbers.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The line, for example "With this, 6 more Households would show as Due soon today."</returns>
    public static string DueSoon(CareSnapshot snapshot, FineTuningValues current, FineTuningValues proposed, DateOnly today)
    {
        var now = CountDueSoon(snapshot, current, today);
        var then = CountDueSoon(snapshot, proposed, today);

        var parts = new List<string>();
        AddChange(parts, then.Persons - now.Persons, "Person", "Persons");
        AddChange(parts, then.Households - now.Households, "Household", "Households");

        return parts.Count == 0
            ? $"No change today.{FromToday}"
            : $"With this, {string.Join(" and ", parts)} would show as Due soon today.{FromToday}";
    }

    /// <summary>How many temporary Circumstances would show as up for review today, against how many do now.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="current">The church's values.</param>
    /// <param name="proposed">The values with the proposed numbers.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The line, for example "With this, 2 Circumstances would show as up for review today, against 1 now."</returns>
    public static string CircumstanceReview(CareSnapshot snapshot, FineTuningValues current, FineTuningValues proposed, DateOnly today)
    {
        var now = CircumstanceReviews.UpForReview(snapshot, current, today).Count;
        var then = CircumstanceReviews.UpForReview(snapshot, proposed, today).Count;
        return then == now
            ? $"No change today.{FromToday}"
            : $"With this, {then} {(then == 1 ? "Circumstance" : "Circumstances")} would show as up for review today, against {now} now.{FromToday}";
    }

    private static (int Persons, int Households) CountDueSoon(CareSnapshot snapshot, FineTuningValues values, DateOnly today)
    {
        // A Person or Household Due soon under two Rules is still one Person or Household.
        var subjects = RuleStates.GetStates(snapshot, values, today)
            .Where(s => s.State == Abstractions.CareList.CareState.DueSoon)
            .Select(s => s.Subject)
            .Distinct()
            .ToList();
        return (subjects.Count(s => s.Unit == Unit.Person), subjects.Count(s => s.Unit == Unit.Household));
    }

    private static void AddChange(List<string> parts, int difference, string one, string many)
    {
        if (difference != 0)
        {
            var count = Math.Abs(difference);
            parts.Add($"{count} {(difference > 0 ? "more" : "fewer")} {(count == 1 ? one : many)}");
        }
    }
}
