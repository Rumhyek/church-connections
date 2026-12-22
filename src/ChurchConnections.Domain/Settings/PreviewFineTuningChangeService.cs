using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says what a proposed Fine tuning change would read as and do today. See <see cref="IPreviewFineTuningChangeService"/>.
/// Saves nothing. The effect line is worked out by <see cref="FineTuningEffects"/> over the rules module.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="values">Reads the church's values.</param>
/// <param name="care">Loads the snapshot the effect lines run over.</param>
/// <param name="time">Says what today is.</param>
public sealed class PreviewFineTuningChangeService(
    IAuthorizeActionProcessor authorize,
    IGetFineTuningValuesProcessor values,
    ILoadCareSnapshotProcessor care,
    TimeProvider time) : IPreviewFineTuningChangeService
{
    /// <inheritdoc />
    public async Task<FineTuningPreview> PreviewAsync(string key, IReadOnlyList<int> numbers, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        var definition = FineTuningDefinitions.Find(key);
        if (definition is null)
        {
            return new FineTuningPreview(null, ["There is no such value."], null, null);
        }

        var problems = FineTuningDefinitions.Problems(definition, numbers);
        if (problems.Count > 0)
        {
            return new FineTuningPreview(null, problems, null, null);
        }

        var current = await values.GetAsync(cancellationToken);
        var proposed = definition.Apply(current, numbers);
        return new FineTuningPreview(
            definition.Sentence(proposed),
            [],
            await EffectLineAsync(key, current, proposed, cancellationToken),
            FineTuningDefinitions.Caution(definition, numbers));
    }

    private async Task<string?> EffectLineAsync(string key, FineTuningValues current, FineTuningValues proposed, CancellationToken cancellationToken)
    {
        if (key is not (FineTuningKeys.DueSoon or FineTuningKeys.CircumstanceReview))
        {
            return null;
        }

        try
        {
            var loaded = await care.LoadAsync(cancellationToken);
            var today = ChurchDay.Today(time);
            return key == FineTuningKeys.DueSoon
                ? FineTuningEffects.DueSoon(loaded.Snapshot, current, proposed, today)
                : FineTuningEffects.CircumstanceReview(loaded.Snapshot, current, proposed, today);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The line is advice and never stops a save: if it cannot be worked out the form shows the sentence alone.
            return null;
        }
    }
}
