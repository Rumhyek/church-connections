using System.Globalization;
using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.LogConnection;

namespace ChurchConnections.Web.Client.CareSheet;

/// <summary>
/// The words and shapes the Care sheet draws: headings, the few words on each group's order, dates, and the legend's
/// names for the Outcomes. The Service returns the content; the page words nothing it was given, only labels.
/// </summary>
public static class CareSheetWords
{
    /// <summary>The shapes that stand for a state on paper. Every state is a shape and a word, never a color.</summary>
    public enum Shape
    {
        /// <summary>A flag: an open Need.</summary>
        Need,

        /// <summary>An open ring: Overdue.</summary>
        Overdue,

        /// <summary>A half-filled circle: Due soon.</summary>
        DueSoon,

        /// <summary>A filled circle: Current.</summary>
        Current,
    }

    /// <summary>The shape of a group's entries.</summary>
    /// <param name="kind">The group.</param>
    /// <returns>The shape.</returns>
    public static Shape ShapeOf(PrintedGroupKind kind) => kind switch
    {
        PrintedGroupKind.Needs => Shape.Need,
        PrintedGroupKind.Overdue => Shape.Overdue,
        _ => Shape.DueSoon,
    };

    /// <summary>A group's heading word. "Need" in the singular when it holds one.</summary>
    /// <param name="kind">The group.</param>
    /// <param name="count">How many entries it holds.</param>
    /// <returns>The word.</returns>
    public static string GroupWord(PrintedGroupKind kind, int count) => kind switch
    {
        PrintedGroupKind.Needs => count == 1 ? "Need" : "Needs",
        PrintedGroupKind.Overdue => "Overdue",
        _ => "Due soon",
    };

    /// <summary>The few words under a group's heading that say how it is ordered.</summary>
    /// <param name="kind">The group.</param>
    /// <returns>The note.</returns>
    public static string GroupNote(PrintedGroupKind kind) => kind switch
    {
        PrintedGroupKind.Needs => "one-off requests, oldest first",
        PrintedGroupKind.Overdue => "most late first",
        _ => "soonest first",
    };

    /// <summary>The word for a number of Needs: "Need" for one, "Needs" otherwise.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The word.</returns>
    public static string NeedsWord(int count) => count == 1 ? "Need" : "Needs";

    /// <summary>A date as "5 Dec", or "5 Dec 2025" when it is not in the year of the day printed.</summary>
    /// <param name="date">The date.</param>
    /// <param name="printedOn">The day printed.</param>
    /// <returns>The text.</returns>
    public static string Date(DateOnly date, DateOnly printedOn) =>
        date.ToString(date.Year == printedOn.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The date printed, as "20 Dec 2026".</summary>
    /// <param name="printedOn">The day printed.</param>
    /// <returns>The text.</returns>
    public static string PrintedOnText(DateOnly printedOn) => printedOn.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The word the glossary gives an Outcome, as the legend names it: Completed, Attempted, Declined.</summary>
    /// <param name="outcome">The Outcome.</param>
    /// <returns>The word.</returns>
    public static string OutcomeWord(Outcome outcome) => outcome switch
    {
        Outcome.Completed => "Completed",
        Outcome.Attempted => "Attempted",
        _ => "Declined",
    };

    /// <summary>The word for a Team's Caregivers on the summary page.</summary>
    public const string CaregiverWord = "Caregiver";

    /// <summary>
    /// The address the Back link leads to: the Team's Care list for a Committee Team, and My visits (which shares the
    /// address) for a Standing one.
    /// </summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>The address.</returns>
    public static string BackAddress(int teamId) => $"/care-list?team={teamId}";

    /// <summary>The words of the Back link.</summary>
    /// <param name="teamType">The Team's type.</param>
    /// <returns>"Back to Care list" or "Back to My visits".</returns>
    public static string BackText(TeamType teamType) => teamType == TeamType.Standing ? "Back to My visits" : "Back to Care list";

    /// <summary>Where on the Timeline a date falls, as a percentage of its width, leaving a little room at both ends.</summary>
    /// <param name="date">The date.</param>
    /// <param name="start">The first day the Timeline covers.</param>
    /// <param name="end">The last day, which is the day printed.</param>
    /// <returns>A number from 1 to 98.5.</returns>
    public static double Position(DateOnly date, DateOnly start, DateOnly end)
    {
        var span = Math.Max(1, end.DayNumber - start.DayNumber);
        var fraction = Math.Clamp((double)(date.DayNumber - start.DayNumber) / span, 0, 1);
        return 1 + (fraction * 97.5);
    }

    /// <summary>A position as CSS text, always with a decimal point.</summary>
    /// <param name="percent">The percentage.</param>
    /// <returns>For example "12.5%".</returns>
    public static string Percent(double percent) => percent.ToString("0.##", CultureInfo.InvariantCulture) + "%";
}
