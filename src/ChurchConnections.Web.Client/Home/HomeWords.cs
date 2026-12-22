using ChurchConnections.Web.Client.Shell;
using System.Globalization;
using ChurchConnections.Abstractions.Home;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Web.Client.CareList;
using ChurchConnections.Web.Client.LogConnection;

namespace ChurchConnections.Web.Client.Home;

/// <summary>
/// The words and addresses of Home. The Service returns numbers, dates and identifiers; this turns them into the
/// sentences a page shows ("3 weeks late", "raised 5 days ago") using the same spans as the Care list
/// (<see cref="CareListWords"/>), and says where a figure or a link leads.
/// </summary>
public static class HomeWords
{
    /// <summary>The address of People with the "Up for review" filter on.</summary>
    public const string PeopleUpForReview = "/people?filter=review";

    /// <summary>The address of People with the Uncovered filter on.</summary>
    public const string PeopleUncovered = "/people?filter=uncovered";

    /// <summary>The address of People with the "Flagged by Import" filter on. It shows an Admin only.</summary>
    public const string PeopleFlaggedByImport = "/people?filter=import";

    /// <summary>The address of the Import section of Settings.</summary>
    public const string SettingsImport = "/settings?section=import";

    /// <summary>The line under the greeting: today, and the Teams the user is a Caregiver on and coordinates.</summary>
    /// <param name="greeting">The greeting.</param>
    /// <returns>For example "Sunday 20 December 2026 · Caregiver on Elders · Coordinator of We Care Committee".</returns>
    public static string Subtitle(HomeGreeting greeting)
    {
        var parts = new List<string> { greeting.Today.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture) };
        if (greeting.CaregiverTeams.Count > 0)
        {
            parts.Add($"Caregiver on {JoinNames(greeting.CaregiverTeams)}");
        }

        if (greeting.CoordinatedTeams.Count > 0)
        {
            parts.Add($"Coordinator of {JoinNames(greeting.CoordinatedTeams)}");
        }

        return string.Join(" · ", parts);
    }

    /// <summary>Joins Team names: "Elders", "Elders and Pastor", "A, B and C".</summary>
    /// <param name="teams">The Teams.</param>
    /// <returns>The names.</returns>
    public static string JoinNames(IReadOnlyList<HomeTeam> teams)
    {
        var names = teams.Select(t => t.Name).ToArray();
        return names.Length <= 1 ? string.Concat(names) : string.Join(", ", names.Take(names.Length - 1)) + " and " + names[^1];
    }

    /// <summary>The place a Team's list is: "My visits" for a Standing Team, "the [Team] Care list" for a Committee Team.</summary>
    /// <param name="team">The Team.</param>
    /// <returns>The words, written to follow "Open" or "on".</returns>
    public static string PlaceName(HomeTeam team) => team.Type == TeamType.Standing ? "My visits" : $"the {team.Name} Care list";

    /// <summary>Where a Team's list is. A Committee Team and a Standing Team share one address; the Team's type decides which screen it shows.</summary>
    /// <param name="team">The Team.</param>
    /// <returns>The address.</returns>
    public static string ListAddress(HomeTeam team) => ListAddress(team.TeamId);

    /// <summary>Where a Team's list is.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>The address.</returns>
    public static string ListAddress(int teamId) => $"/care-list?team={teamId}";

    /// <summary>Where a Team's figure leads when it has no group: its Care list, or for a Standing Team its Households page.</summary>
    /// <param name="team">The Team.</param>
    /// <returns>The address.</returns>
    public static string WaitingAddress(HomeTeam team) =>
        team.Type == TeamType.Standing ? $"/care-list/households?team={team.TeamId}" : ListAddress(team);

    /// <summary>The address of a Person's page.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>The address.</returns>
    public static string PersonAddress(int personId) => $"/people/{personId}";

    /// <summary>The address of Log a Connection with a row's Visitee chosen, from the Need when the row is a Need.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The address.</returns>
    public static string LogAddress(HomeRow row) => LogLink.Href(
        row.NeedId is { } need ? LogStart.ForNeed(need)
        : row.IsHousehold ? LogStart.ForHouseholdRow(row.SubjectId, row.RuleId!.Value)
        : LogStart.ForRow(row.PersonId, row.RuleId!.Value));

    /// <summary>Which Team a row is on, and for a Committee Team why it is the user's.</summary>
    /// <param name="row">The row.</param>
    /// <returns>For example "Elders" or "We Care Committee · your Assignment".</returns>
    public static string TeamLabel(HomeRow row) =>
        row.Team.Type == TeamType.Committee && row.IsAssignment ? $"{row.Team.Name} · your Assignment" : row.Team.Name;

    /// <summary>Why a row is there, in plain words.</summary>
    /// <param name="row">The row.</param>
    /// <returns>For example "Yearly Elder visit · 3 weeks late" or "Had a fall at home · raised 5 days ago".</returns>
    public static string Why(HomeRow row)
    {
        if (row.IsNeed)
        {
            var raised = row.DaysSinceRaised is > 0 and var days ? $"raised {CareListWords.Span(days)} ago" : "raised today";
            if (row.NeedText is null)
            {
                return $"A {row.NeedReason?.Label ?? Abstractions.Settings.LabelledItem.NeutralLabel} · {raised}";
            }

            return row.NeedReason is { } reason ? $"{row.NeedText} · {reason.Label} · {raised}" : $"{row.NeedText} · {raised}";
        }

        return $"{row.RuleName} · {Due(row.DaysUntilDue ?? 0)}";
    }

    /// <summary>How late a row is or when it is due.</summary>
    /// <param name="daysUntilDue">Days until due, negative once late.</param>
    /// <returns>For example "3 weeks late", "due today" or "due in 12 days".</returns>
    public static string Due(int daysUntilDue) => daysUntilDue switch
    {
        < 0 => $"{CareListWords.Span(daysUntilDue)} late",
        0 => "due today",
        _ => $"due in {CareListWords.Span(daysUntilDue)}",
    };

    /// <summary>The sentence over a Team's "No one going" or "No Caregiver yet" group.</summary>
    /// <param name="waiting">The Team's entry.</param>
    /// <returns>For example "5 due on We Care Committee have no one going yet."</returns>
    public static string WaitingSentence(HomeTeamWaiting waiting)
    {
        var n = waiting.Count;
        return waiting.Team.Type == TeamType.Standing
            ? $"{n} {(n == 1 ? "Household" : "Households")} on {waiting.Team.Name} {(n == 1 ? "has" : "have")} no Caregiver yet."
            : $"{n} due on {waiting.Team.Name} {(n == 1 ? "has" : "have")} no one going yet.";
    }

    /// <summary>The line for a Team that has nothing waiting.</summary>
    /// <param name="team">The Team.</param>
    /// <returns>For example "Everyone due on We Care Committee has someone going."</returns>
    public static string SettledSentence(HomeTeam team) =>
        team.Type == TeamType.Standing ? $"Every Household on {team.Name} has a Caregiver." : $"Everyone due on {team.Name} has someone going.";

    /// <summary>What a Circumstance up for review says about its date.</summary>
    /// <param name="review">The review.</param>
    /// <returns>For example "In hospital · review was due 17 Dec 2026".</returns>
    public static string ReviewLine(HomeReview review)
    {
        var what = review.Circumstance?.Label ?? "A Circumstance";
        var when = review.DaysUntilReview < 0 ? "was due" : "due";
        return $"{what} · review {when} {DateWords.Full(review.ReviewDate)}";
    }

    /// <summary>The words under the days-since-Import figure.</summary>
    /// <param name="import">The Import part.</param>
    /// <returns>"Time for a new Import" once past the reminder age, otherwise the date of the last Import.</returns>
    public static string ImportSub(HomeImport import) =>
        import.IsPastReminder ? "Time for a new Import"
        : import.LastImportOn is { } date ? $"On {DateWords.Full(date)}" : "No Import yet";
}
