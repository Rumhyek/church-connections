namespace ChurchConnections.Abstractions.Import;

/// <summary>Sets the age after which the Admin is reminded to Import. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>SetImportReminderAgeService</c>.</remarks>
public interface ISetImportReminderAgeService
{
    /// <summary>The fewest days the reminder may be set to.</summary>
    const int MinimumDays = 7;

    /// <summary>The most days the reminder may be set to.</summary>
    const int MaximumDays = 365;

    /// <summary>Sets the reminder age.</summary>
    /// <param name="days">A number of days from <see cref="MinimumDays"/> to <see cref="MaximumDays"/>.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when it is saved.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="days"/> is outside the range. The value is refused, not adjusted.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task SetAsync(int days, CancellationToken cancellationToken = default);
}
