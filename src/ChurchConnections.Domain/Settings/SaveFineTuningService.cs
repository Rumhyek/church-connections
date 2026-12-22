using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Validates and saves one Fine tuning entry. See <see cref="ISaveFineTuningService"/>. The numbers go on the
/// <see cref="Church"/>, which is audited, so the context writes the value before and after to the audit table when it
/// saves. Nothing is recalculated: states are computed on read (ADR 0008), so the next read follows the new values.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveFineTuningService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveFineTuningService
{
    /// <inheritdoc />
    public async Task<SaveFineTuningResult> SaveAsync(string key, IReadOnlyList<int> numbers, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        var definition = FineTuningDefinitions.Find(key);
        if (definition is null)
        {
            return new SaveFineTuningResult(null, ["There is no such value."]);
        }

        var problems = FineTuningDefinitions.Problems(definition, numbers);
        if (problems.Count > 0)
        {
            return new SaveFineTuningResult(null, problems);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var church = await context.Churches.SingleAsync(c => c.Id == context.CurrentChurchId, cancellationToken);
        church.FineTuning = definition.Apply(church.FineTuning, numbers);
        await context.SaveChangesAsync(cancellationToken);

        return new SaveFineTuningResult(FineTuningDefinitions.ToEntry(definition, church.FineTuning), []);
    }
}
