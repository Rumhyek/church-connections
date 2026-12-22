using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Saves the Circumstance types list. See <see cref="ISaveCircumstanceTypesService"/>. An ongoing type is saved with no
/// review period whatever the draft carries; a temporary one needs a period of 1 to 365 days.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveCircumstanceTypesService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveCircumstanceTypesService
{
    /// <summary>The shortest default review period, in days.</summary>
    public const int LeastReviewDays = 1;

    /// <summary>The longest default review period, in days.</summary>
    public const int MostReviewDays = 365;

    /// <inheritdoc />
    public async Task<SaveListResult> SaveAsync(IReadOnlyList<CircumstanceTypeDraft> types, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var uses = await ListWordUses.OfCircumstanceTypesAsync(context, cancellationToken);

        return await WordListSaver.SaveAsync(
            context, context.CircumstanceTypes, types, uses,
            new WordListHooks<CircumstanceType, CircumstanceTypeDraft>(
                "Circumstance", d => d.Id, d => d.Name, Problems,
                d => new CircumstanceType { Name = d.Name },
                (word, d) =>
                {
                    word.IsTemporary = d.IsTemporary;
                    word.DefaultReviewDays = d.IsTemporary ? d.DefaultReviewDays : null;
                    word.IsSensitive = d.IsSensitive;
                }),
            cancellationToken);
    }

    private static IEnumerable<string> Problems(CircumstanceTypeDraft draft)
    {
        if (draft.IsTemporary && draft.DefaultReviewDays is not (>= LeastReviewDays and <= MostReviewDays))
        {
            yield return $"Give \u201c{(draft.Name ?? "").Trim()}\u201d a review period of {LeastReviewDays} to {MostReviewDays} days.";
        }
    }
}
