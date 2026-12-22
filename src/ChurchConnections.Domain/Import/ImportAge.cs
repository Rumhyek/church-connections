namespace ChurchConnections.Domain.Import;

/// <summary>How old the last Import is against the reminder age. The one place that says when the reminder is due, so the section, the Settings list and Home agree.</summary>
/// <param name="Days">Whole days since the last Import, or <see langword="null"/> when there has been none.</param>
/// <param name="IsPastReminder">Whether it is time for an Import: the last one is older than the reminder age, or there has not been one.</param>
/// <param name="DaysUntilReminder">When not due, the days until it is. <see langword="null"/> when due or there has been no Import.</param>
internal sealed record ImportAge(int? Days, bool IsPastReminder, int? DaysUntilReminder)
{
    /// <summary>Works out the age.</summary>
    /// <param name="lastImportOn">The day of the last Import, or <see langword="null"/>.</param>
    /// <param name="today">Today.</param>
    /// <param name="reminderDays">The reminder age in days.</param>
    /// <returns>The age.</returns>
    public static ImportAge Of(DateOnly? lastImportOn, DateOnly today, int reminderDays)
    {
        if (lastImportOn is not { } last)
        {
            return new ImportAge(null, true, null);
        }

        var days = today.DayNumber - last.DayNumber;
        return days > reminderDays ? new ImportAge(days, true, null) : new ImportAge(days, false, reminderDays - days + 1);
    }
}
