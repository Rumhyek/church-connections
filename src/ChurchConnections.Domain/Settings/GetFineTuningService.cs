using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>Reads the six Fine tuning entries. See <see cref="IGetFineTuningService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="values">Reads the church's values.</param>
public sealed class GetFineTuningService(IAuthorizeActionProcessor authorize, IGetFineTuningValuesProcessor values) : IGetFineTuningService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<FineTuningEntry>> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var current = await values.GetAsync(cancellationToken);
        return FineTuningDefinitions.All.Select(d => FineTuningDefinitions.ToEntry(d, current)).ToList();
    }
}
