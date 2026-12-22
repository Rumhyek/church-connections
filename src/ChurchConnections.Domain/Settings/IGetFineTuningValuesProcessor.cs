namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Reads the current church's Fine tuning values on their own, without loading the rest of the care data. The rules
/// module reads no settings (ADR 0011), so a Service that must pass the values to it loads them, either here or with the
/// whole snapshot through <see cref="RulesModule.ILoadCareSnapshotProcessor"/>.
/// </summary>
/// <remarks>Implemented by <see cref="GetFineTuningValuesProcessor"/>. Each value has its default when the church has never changed it.</remarks>
public interface IGetFineTuningValuesProcessor
{
    /// <summary>Gets the current church's values.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The values.</returns>
    Task<FineTuningValues> GetAsync(CancellationToken cancellationToken = default);
}
