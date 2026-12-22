namespace ChurchConnections.Abstractions.Settings;

/// <summary>The lengths a Timeline may have, in months.</summary>
public static class TimelineLengthChoices
{
    /// <summary>The four choices: 6, 12, 18 and 24 months.</summary>
    public static IReadOnlyList<int> Months { get; } = [6, 12, 18, 24];

    /// <summary>The usual choice, and the length a new church starts with.</summary>
    public const int Usual = 12;
}

/// <summary>Gets how many months every Timeline in the app looks back. Any signed-in Login.</summary>
/// <remarks>
/// Implemented in Domain by <c>GetTimelineLengthService</c>. Not Admin only: it is the one value the Care list, My visits,
/// the Person page, the Care sheet and Timelines all read, so everyone who sees a Timeline may ask for it.
/// </remarks>
public interface IGetTimelineLengthService
{
    /// <summary>Gets the church's Timeline length.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>6, 12, 18 or 24.</returns>
    /// <exception cref="NotPermittedException">Nobody is signed in.</exception>
    Task<int> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>Sets how many months every Timeline in the app looks back. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>SaveTimelineLengthService</c>. It applies at once, for everyone.</remarks>
public interface ISaveTimelineLengthService
{
    /// <summary>Sets the church's Timeline length.</summary>
    /// <param name="months">One of <see cref="TimelineLengthChoices.Months"/>.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or a problem when the value is not one of the four.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveSettingsResult> SaveAsync(int months, CancellationToken cancellationToken = default);
}
