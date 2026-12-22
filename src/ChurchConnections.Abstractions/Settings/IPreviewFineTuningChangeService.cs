namespace ChurchConnections.Abstractions.Settings;

/// <summary>Says what changing one Fine tuning entry would read as and do today. Saves nothing. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>PreviewFineTuningChangeService</c>, which runs the rules module with the church's values and again with the proposed ones.</remarks>
public interface IPreviewFineTuningChangeService
{
    /// <summary>Previews one entry with proposed numbers.</summary>
    /// <param name="key">One of <see cref="FineTuningKeys"/>.</param>
    /// <param name="numbers">The proposed numbers, in the order of <see cref="FineTuningEntry.Numbers"/>.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The sentence, any problems, and the effect line when there is one.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<FineTuningPreview> PreviewAsync(string key, IReadOnlyList<int> numbers, CancellationToken cancellationToken = default);
}
