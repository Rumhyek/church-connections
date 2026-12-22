using ChurchConnections.Web.Client.Shell;
using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.MyVisits;
using ChurchConnections.Web.Client.CareList;

namespace ChurchConnections.Web.Client.MyVisits;

/// <summary>
/// The words My visits puts on what <see cref="IGetMyVisitsService"/> returns: headings, how late a row is, the pace
/// line, the buttons. The Service returns numbers, dates and flags; the page words them.
/// </summary>
public static class MyVisitsWords
{
    /// <summary>The page's heading: "My visits" for the signed-in Caregiver, "[Name]'s visits" for a Caregiver named by the Coordinator, and "Visits" when no one's list is the main one.</summary>
    /// <param name="visits">The page.</param>
    /// <returns>The heading.</returns>
    public static string Heading(TeamVisits visits) =>
        visits.Main is null ? "Visits" : visits.MainIsSignedInUser ? "My visits" : CaregiverTitle(visits.Main);

    /// <summary>The title of one Caregiver's list: "[Name]'s visits", or the name of the rows nobody holds.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The title.</returns>
    public static string CaregiverTitle(MyVisitsList list) => list.CaregiverId is null ? list.CaregiverName : $"{list.CaregiverName}'s visits";

    /// <summary>The sentence for a user who is not a Caregiver on the Team.</summary>
    /// <param name="visits">The page.</param>
    /// <returns>The sentence.</returns>
    public static string NotACaregiver(TeamVisits visits) => $"You are not a Caregiver on the {visits.TeamName} Team, so here are its Caregivers' lists.";

    /// <summary>How late a row is, when it is due, or how long a Need has waited: "4 weeks late", "Due in 3 weeks", "Need raised 6 days ago".</summary>
    /// <param name="row">The row.</param>
    /// <param name="today">Today.</param>
    /// <returns>The lead of the row's facts.</returns>
    public static string When(MyVisitsRow row, DateOnly today)
    {
        if (row.Need is { } need)
        {
            var waited = today.DayNumber - need.RaisedOn.DayNumber;
            return waited <= 0 ? "Need raised today" : $"Need raised {CareListWords.Span(waited)} ago";
        }

        var days = row.DaysUntilDue ?? 0;
        return days switch
        {
            < 0 => $"{CareListWords.Capitalize(CareListWords.Span(days))} late",
            0 => "Due today",
            _ => $"Due in {CareListWords.Span(days)}",
        };
    }

    /// <summary>The last visit: "Last visit 5 Dec 2026", with "by [name]" when someone other than the list's Caregiver made it.</summary>
    /// <param name="row">The row.</param>
    /// <param name="listCaregiverId">The Caregiver whose list the row is on.</param>
    /// <returns>The words, or <see langword="null"/> for a Need or a row never visited.</returns>
    public static string? LastVisit(MyVisitsRow row, int? listCaregiverId)
    {
        if (row.LastVisit is not { } last)
        {
            return row.IsNeed ? null : $"No {Noun(row)} yet";
        }

        var text = $"Last {Noun(row)} {DateWords.Full(last.Date)}";
        return last.CaregiverId == listCaregiverId ? text : $"{text} by {last.CaregiverName}";
    }

    /// <summary>"visit" for a Rule that is for a Visit, otherwise "Connection".</summary>
    /// <param name="row">The row.</param>
    /// <returns>The noun.</returns>
    public static string Noun(MyVisitsRow row) => row.Rule is { IsVisit: false } ? "Connection" : "visit";

    /// <summary>What the Log action calls what it records: the Rule's Kinds in lower case joined with "or", or "visit" for a Need.</summary>
    /// <param name="row">The row.</param>
    /// <returns>For example "visit", "call" or "card or call".</returns>
    public static string KindWord(MyVisitsRow row) =>
        row.Rule is { } rule ? string.Join(" or ", rule.KindNames.Select(k => k.ToLowerInvariant())) : "visit";

    /// <summary>The one-tap button: "Visited today", or "Done today" when the Rule is not for a Visit.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The words.</returns>
    public static string QuickLogWord(MyVisitsRow row) => row.Rule is { IsVisit: true } ? "Visited today" : "Done today";

    /// <summary>The pace in plain words: "50 Households · about one visit every week".</summary>
    /// <param name="pace">The pace.</param>
    /// <returns>The line.</returns>
    public static string Pace(MyVisitsPace pace)
    {
        var held = pace.AllHouseholds
            ? $"{pace.Held} {(pace.Held == 1 ? "Household" : "Households")}"
            : pace.AllPersons ? $"{pace.Held} {(pace.Held == 1 ? "Person" : "Persons")}" : $"{pace.Held} on your list";
        return $"{held} · about one {(pace.AllVisits ? "visit" : "Connection")} every {Every(pace.DaysBetween)}";
    }

    /// <summary>A gap in days as the thing "every" is followed by: "week", "2 weeks", "month", "3 months", "year".</summary>
    /// <param name="days">The days between.</param>
    /// <returns>The words.</returns>
    public static string Every(int days)
    {
        if (days <= 1)
        {
            return "day";
        }

        if (days < 6)
        {
            return $"{days} days";
        }

        if (days <= 9)
        {
            return "week";
        }

        if (days < 25)
        {
            return $"{(int)Math.Round(days / 7.0)} weeks";
        }

        if (days < 45)
        {
            return "month";
        }

        return days < 330 ? $"{(int)Math.Round(days / 30.4)} months" : "year";
    }

    /// <summary>The words that describe a row's Timeline to a screen reader.</summary>
    /// <param name="row">The row.</param>
    /// <param name="months">The Timeline length in months.</param>
    /// <returns>For example "Last 12 months: 3 Connections, 2 completed. Latest: Visit by Ben Yarrowby, 5 Dec 2026, completed."</returns>
    public static string TimelineSummary(MyVisitsRow row, int months)
    {
        if (row.Connections.Count == 0)
        {
            return $"Last {months} months: no Connections.";
        }

        var latest = row.Connections.OrderBy(c => c.Date).ThenBy(c => c.ConnectionId).Last();
        var completed = row.Connections.Count(c => c.Outcome == Abstractions.LogConnection.Outcome.Completed);
        var many = row.Connections.Count == 1 ? "1 Connection" : $"{row.Connections.Count} Connections";
        return $"Last {months} months: {many}, {completed} completed. Latest: {latest.KindName} by {latest.CaregiverName}, {DateWords.Full(latest.Date)}, {latest.Outcome.ToString().ToLowerInvariant()}.";
    }
}
