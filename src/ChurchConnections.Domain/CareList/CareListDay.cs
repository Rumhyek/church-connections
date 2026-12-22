namespace ChurchConnections.Domain.CareList;

/// <summary>The day the Care list Services treat as today: the same one every Service in Domain takes from the clock.</summary>
internal static class CareListDay
{
    /// <summary>Gets today's date from the clock.</summary>
    /// <param name="time">The clock.</param>
    /// <returns>Today.</returns>
    public static DateOnly Today(TimeProvider time) => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
}
