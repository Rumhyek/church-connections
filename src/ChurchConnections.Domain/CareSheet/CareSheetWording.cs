using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.CareSheet;

/// <summary>
/// The words the Care sheet puts on what the rules module decides: how late an entry is, when it is due, how long a Need
/// has waited, and a Caregiver's short name. The module never words anything.
/// </summary>
internal static class CareSheetWording
{
    /// <summary>How late an entry is, when it is due, or how long a Need has waited.</summary>
    /// <param name="row">The row.</param>
    /// <param name="today">Today.</param>
    /// <returns>For example "3 weeks late", "Due in 5 days" or "Raised 2 days ago".</returns>
    public static string When(CareRow row, DateOnly today)
    {
        if (row.NeedRaisedOn is { } raised)
        {
            var waited = today.DayNumber - raised.DayNumber;
            return waited <= 0 ? "Raised today" : $"Raised {Span(waited)} ago";
        }

        var days = row.State?.DaysUntilDue ?? 0;
        return days switch
        {
            < 0 => $"{Span(days)} late",
            0 => "Due today",
            _ => $"Due in {Span(days)}",
        };
    }

    /// <summary>A Caregiver's short name for a narrow column: an initial and the last name.</summary>
    /// <param name="firstName">First name.</param>
    /// <param name="lastName">Last name.</param>
    /// <returns>For example "B. Yarrowby".</returns>
    public static string ShortName(string firstName, string lastName) =>
        firstName.Length == 0 ? lastName : $"{firstName[0]}. {lastName}";

    /// <summary>A number of days in plain words, the same words the Care list uses: "5 days", "3 weeks", "4 months", "2 years".</summary>
    private static string Span(int days)
    {
        days = Math.Abs(days);
        return days switch
        {
            0 => "no time",
            1 => "1 day",
            < 14 => $"{days} days",
            < 60 => $"{days / 7} weeks",
            < 730 => $"{days / 30} months",
            _ => $"{days / 365} years",
        };
    }
}
