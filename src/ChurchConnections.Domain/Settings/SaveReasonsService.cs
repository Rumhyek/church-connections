using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Saves the Reasons list. See <see cref="ISaveReasonsService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveReasonsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveReasonsService
{
    /// <inheritdoc />
    public async Task<SaveListResult> SaveAsync(IReadOnlyList<ReasonDraft> reasons, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var uses = await ListWordUses.OfReasonsAsync(context, cancellationToken);

        return await WordListSaver.SaveAsync(
            context, context.Reasons, reasons, uses,
            new WordListHooks<Reason, ReasonDraft>(
                "Reason", d => d.Id, d => d.Name, _ => [],
                d => new Reason { Name = d.Name },
                (word, d) => word.IsSensitive = d.IsSensitive),
            cancellationToken);
    }
}
