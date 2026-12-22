using ChurchConnections.Abstractions.LogConnection;
using Microsoft.AspNetCore.WebUtilities;

namespace ChurchConnections.Web.Client.LogConnection;

/// <summary>
/// The address of a link to Log a Connection. Every page that links to Log builds its address here, so the shell's dialog
/// and the Log page read it the same way: on a wide window the dialog opens over the page, on a narrow one the page opens.
/// </summary>
/// <remarks>
/// Link from a due row with <see cref="LogStart.ForRow"/> or <see cref="LogStart.ForNeed"/>, and not from the Person alone,
/// so the pre-fill is exact. The dialog is <see cref="LogDialog"/>; the form is <see cref="LogForm"/>; the page is
/// <c>LogConnectionPage</c> in the Web project.
/// </remarks>
public static class LogLink
{
    /// <summary>The path of the Log page.</summary>
    public const string Path = "/log";

    /// <summary>Builds the address for a starting point.</summary>
    /// <param name="start">Where the form starts from.</param>
    /// <returns>The address, for example <c>/log?person=12&amp;rule=3</c> or <c>/log?household=4&amp;rule=1</c>, or <c>/log</c> for nothing.</returns>
    public static string Href(LogStart start)
    {
        var query = new List<string>();
        Add(query, "person", start.PersonId);
        Add(query, "household", start.HouseholdId);
        Add(query, "rule", start.RuleId);
        Add(query, "need", start.NeedId);
        Add(query, "connection", start.ConnectionId);
        return query.Count == 0 ? Path : Path + "?" + string.Join("&", query);
    }

    /// <summary>Reads the starting point back out of an address.</summary>
    /// <param name="uri">The address.</param>
    /// <returns>The starting point, <see cref="LogStart.Empty"/> when the address carries none.</returns>
    public static LogStart FromUri(Uri uri)
    {
        var query = QueryHelpers.ParseQuery(uri.Query);
        int? Read(string name) => query.TryGetValue(name, out var value) && int.TryParse(value, out var id) ? id : null;
        return new LogStart(Read("person"), Read("rule"), Read("need"), Read("connection"), Read("household"));
    }

    /// <summary>Whether an address is the Log page, with or without a query.</summary>
    /// <param name="uri">The address.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public static bool IsLog(Uri uri) => string.Equals(uri.AbsolutePath.TrimEnd('/'), Path, StringComparison.OrdinalIgnoreCase);

    private static void Add(List<string> query, string name, int? value)
    {
        if (value is { } id)
        {
            query.Add($"{name}={id}");
        }
    }
}
