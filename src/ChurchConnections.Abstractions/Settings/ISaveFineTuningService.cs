namespace ChurchConnections.Abstractions.Settings;

/// <summary>The result of <see cref="ISaveFineTuningService.SaveAsync"/>.</summary>
/// <param name="Entry">The entry as saved, or <see langword="null"/> when nothing was saved.</param>
/// <param name="Problems">Why nothing was saved, each naming the range. Empty when it was saved.</param>
public sealed record SaveFineTuningResult(FineTuningEntry? Entry, IReadOnlyList<string> Problems);

/// <summary>Validates and saves one Fine tuning entry. Admin only.</summary>
/// <remarks>
/// Implemented in Domain by <c>SaveFineTuningService</c>. There is no separate reset: "Back to the default" fills the
/// default into the form and is saved like any other change. The change is recorded in the audit table.
/// </remarks>
public interface ISaveFineTuningService
{
    /// <summary>Saves one entry's numbers and leaves the other entries as they were. A number outside its limit is refused, never adjusted.</summary>
    /// <param name="key">One of <see cref="FineTuningKeys"/>.</param>
    /// <param name="numbers">The numbers, in the order of <see cref="FineTuningEntry.Numbers"/>.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The saved entry, or the problems.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveFineTuningResult> SaveAsync(string key, IReadOnlyList<int> numbers, CancellationToken cancellationToken = default);
}
