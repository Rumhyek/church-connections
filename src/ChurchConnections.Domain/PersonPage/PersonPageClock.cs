namespace ChurchConnections.Domain.PersonPage;

/// <summary>Gives the Person page's Services the one day they treat as today.</summary>
internal static class PersonPageClock
{
    /// <summary>The current UTC date from the injected clock, the way every Service takes today.</summary>
    /// <param name="time">The clock.</param>
    /// <returns>Today.</returns>
    public static DateOnly Today(TimeProvider time) => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
}
