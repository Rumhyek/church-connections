using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Web.Client.LogConnection;

namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// The addresses of the app's pages, built in one place so a page is never linked two ways. Log is built by
/// <see cref="LogLink"/> and Settings by <c>SettingsAddress</c>; they are the same single places and this reaches them. The
/// route table that reads an address back is <see cref="ShellNavigation"/>.
/// </summary>
public static class AppAddress
{
    /// <summary>Home.</summary>
    public const string Home = "/";

    /// <summary>The People page.</summary>
    public const string People = "/people";

    /// <summary>The Care list, which opens on a Team chooser.</summary>
    public const string CareList = "/care-list";

    /// <summary>The People page narrowed by one of its chips.</summary>
    /// <param name="filter">The chip's key: "review", "uncovered" or "import".</param>
    /// <returns>For example <c>/people?filter=review</c>.</returns>
    public static string PeopleFiltered(string filter) => $"{People}?filter={filter}";

    /// <summary>A Person's page.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>For example <c>/people/12</c>.</returns>
    public static string Person(int personId) => $"{People}/{personId}";

    /// <summary>A Team's list. A Committee Team and a Standing Team share one address; the Team's type decides which screen it shows.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>For example <c>/care-list?team=2</c>.</returns>
    public static string TeamList(int teamId) => $"{CareList}?team={teamId}";

    /// <summary>A Standing Team's Households page.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>For example <c>/care-list/households?team=2</c>.</returns>
    public static string Households(int teamId) => $"{CareList}/households?team={teamId}";

    /// <summary>A Team's Care sheet.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>For example <c>/care-sheet?team=2</c>.</returns>
    public static string CareSheet(int teamId) => $"/care-sheet?team={teamId}";

    /// <summary>The Log form, started from a point.</summary>
    /// <param name="start">Where the form starts from.</param>
    /// <returns>The address, built by <see cref="LogLink"/>.</returns>
    public static string Log(LogStart start) => LogLink.Href(start);
}
