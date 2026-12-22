namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// The day a component treats as today when a Service has not told it. The app has no time-zone setting and every
/// timestamp is UTC, so this is the UTC date, the same day the Services use (see <c>ChurchDay</c> in Domain, which
/// Web.Client may not reference).
/// </summary>
public static class ClientClock
{
    /// <summary>Gets today's date from the clock.</summary>
    /// <param name="time">The clock.</param>
    /// <returns>Today, the UTC date.</returns>
    public static DateOnly Today(TimeProvider time) => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
}
