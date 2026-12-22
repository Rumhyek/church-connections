namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// The one way a number of days is put into words on any page, so the same span never reads two ways between the Care list,
/// My visits, Home, the Person page and the Timelines. A Service returns days; a page words them here.
/// </summary>
public static class DayWords
{
    /// <summary>A length of time in plain words: "1 day", "5 days", "3 weeks", "4 months", "2 years".</summary>
    /// <param name="days">The number of days. The sign is ignored.</param>
    /// <returns>The words.</returns>
    public static string Span(int days)
    {
        days = Math.Abs(days);
        if (days == 1)
        {
            return "1 day";
        }

        if (days < 14)
        {
            return $"{days} days";
        }

        if (days < 60)
        {
            return $"{(int)Math.Round(days / 7.0)} weeks";
        }

        var months = (int)Math.Round(days / 30.4);
        return months >= 18 ? $"{(int)Math.Round(days / 365.0)} years" : $"{months} months";
    }

    /// <summary>How late something is or when it is due.</summary>
    /// <param name="daysUntilDue">Days until due, negative once late.</param>
    /// <returns>For example "3 weeks late", "due today" or "due in 12 days", to be capitalised by a page that leads with it.</returns>
    public static string Due(int daysUntilDue) => daysUntilDue switch
    {
        < 0 => $"{Span(daysUntilDue)} late",
        0 => "due today",
        _ => $"due in {Span(daysUntilDue)}",
    };
}
