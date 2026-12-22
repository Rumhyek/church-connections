using System.Globalization;
using ChurchConnections.Abstractions.CareList;

namespace ChurchConnections.Web.Client.CareList;

/// <summary>The words the Care list pages put on dates and spans. A page words things; the Services return days and dates.</summary>
public static class CareListWords
{
    /// <summary>A number of days in plain words: "5 days", "3 weeks", "4 months", "2 years".</summary>
    /// <param name="days">The days. Negative values are treated as their size.</param>
    /// <returns>The span.</returns>
    public static string Span(int days)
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

    /// <summary>The words that stand for a Need: its text, or when its text is withheld the Reason's neutral label.</summary>
    /// <param name="need">The Need.</param>
    /// <returns>The words.</returns>
    public static string NeedWords(CareListNeed need) =>
        need.Text ?? $"A {need.Reason?.Label ?? Abstractions.Settings.LabelledItem.NeutralLabel}";

    /// <summary>How late a row is, or when it is due, or how long a Need has waited, as the item's lead.</summary>
    /// <param name="row">The row.</param>
    /// <param name="today">Today.</param>
    /// <returns>For example "3 weeks late", "Due in 5 days" or "Raised 2 days ago".</returns>
    public static string When(CommitteeCareRow row, DateOnly today)
    {
        if (row.Need is { } need)
        {
            var waited = today.DayNumber - need.RaisedOn.DayNumber;
            return waited <= 0 ? "Raised today" : $"Raised {Span(waited)} ago";
        }

        var days = row.DaysUntilDue ?? 0;
        return days switch
        {
            < 0 => $"{Span(days)} late",
            0 => "Due today",
            _ => $"Due in {Span(days)}",
        };
    }

    /// <summary>A date as "5 Dec 2026".</summary>
    /// <param name="date">The date.</param>
    /// <returns>The text.</returns>
    public static string Date(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The sentence under a row's Timeline: how long since the last completed Connection, and by whom.</summary>
    /// <param name="row">The row.</param>
    /// <param name="today">Today.</param>
    /// <param name="months">The Timeline length in months.</param>
    /// <returns>The bold lead and the quieter rest.</returns>
    public static (string Lead, string Remainder) Caption(CommitteeCareRow row, DateOnly today, int months)
    {
        if (row.LastCompleted is { } last)
        {
            var ago = today.DayNumber - last.Date.DayNumber;
            var lead = ago <= 0 ? "Completed today." : $"{Span(ago)} since the last completed Connection.";
            return (lead, $"{last.KindName} by {last.CaregiverName}, {Date(last.Date)}. {row.CompletedInSpan} completed in {months} months.");
        }

        var tried = row.LastAttempt is { } attempt
            ? $"Last tried: {attempt.KindName} by {attempt.CaregiverName}, {Date(attempt.Date)}, {attempt.Outcome.ToString().ToLowerInvariant()}."
            : "No attempts either.";
        return ($"No completed Connection in {months} months.", tried);
    }

    /// <summary>The first letter in capitals.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with its first letter in capitals.</returns>
    public static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>The address of the Log form for a row, carrying the Rule or Need so that the form pre-fills exactly.</summary>
    /// <param name="row">The row.</param>
    /// <returns>For example <c>/log?person=12&amp;rule=3</c>, <c>/log?household=4&amp;rule=3</c> or <c>/log?person=12&amp;need=7</c>.</returns>
    public static string LogAddress(CommitteeCareRow row)
    {
        var t = row.Target;
        var who = t.HouseholdId is { } household ? $"household={household}" : $"person={row.Subject.PersonId}";
        return t.NeedId is { } need ? $"/log?{who}&need={need}" : $"/log?{who}&rule={t.RuleId}";
    }
}
