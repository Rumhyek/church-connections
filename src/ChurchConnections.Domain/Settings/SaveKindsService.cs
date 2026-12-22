using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Saves the Kinds list. See <see cref="ISaveKindsService"/>. A new Kind must come with a picture and a color from the
/// fixed sets (<see cref="KindPicture"/>, <see cref="KindColor"/>), so no Connection is ever drawn without a mark. A Kind
/// already there keeps the mark it has: a mark is chosen on adding only. Whether a Kind offers Mood is set under Mood.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveKindsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveKindsService
{
    /// <inheritdoc />
    public async Task<SaveListResult> SaveAsync(IReadOnlyList<KindDraft> kinds, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var uses = await ListWordUses.OfKindsAsync(context, cancellationToken);

        return await WordListSaver.SaveAsync(
            context, context.Kinds, kinds, uses,
            new WordListHooks<Kind, KindDraft>(
                "Kind", d => d.Id, d => d.Name, Problems,
                d => new Kind { Name = d.Name, Picture = d.Picture!.Value, Color = d.Color!.Value },
                (_, _) => { }),
            cancellationToken);
    }

    private static IEnumerable<string> Problems(KindDraft draft)
    {
        if (draft.Id is not null)
        {
            yield break;
        }

        var name = (draft.Name ?? "").Trim();
        if (draft.Picture is not { } picture || !Enum.IsDefined(picture))
        {
            yield return $"Choose a picture for \u201c{name}\u201d.";
        }

        if (draft.Color is not { } color || !Enum.IsDefined(color))
        {
            yield return $"Choose a color for \u201c{name}\u201d.";
        }
    }
}
