using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says what renaming a word would touch. See <see cref="IPreviewListRenameService"/>. Only counts are returned, so it
/// discloses nothing a Sensitive word protects.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class PreviewListRenameService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IPreviewListRenameService
{
    /// <inheritdoc />
    public async Task<ListRenamePreview> PreviewAsync(ConfiguredList list, int wordId, string newName, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var name = (newName ?? "").Trim();
        var (names, uses, others, singular) = list switch
        {
            ConfiguredList.Kinds => (await NamesAsync(context.Kinds), await ListWordUses.OfKindsAsync(context, cancellationToken), "Connection", "Kind"),
            ConfiguredList.Reasons => (await NamesAsync(context.Reasons), await ListWordUses.OfReasonsAsync(context, cancellationToken), "Connection", "Reason"),
            ConfiguredList.MembershipStatuses => (await NamesAsync(context.MembershipStatuses), await ListWordUses.OfMembershipStatusesAsync(context, cancellationToken), "Person", "Membership status"),
            _ => (await NamesAsync(context.CircumstanceTypes), await ListWordUses.OfCircumstanceTypesAsync(context, cancellationToken), "Person", "Circumstance"),
        };

        var use = uses.TryGetValue(wordId, out var found) ? found : WordUse.None;
        var taken = name.Length > 0 && names.Any(n => n.Id != wordId && string.Equals(n.Name, name, StringComparison.OrdinalIgnoreCase));
        if (taken)
        {
            return new ListRenamePreview(use.Rules, use.Others, true, $"There is already a {singular} called \u201c{name}\u201d.");
        }

        var parts = new List<string>();
        if (use.Others > 0)
        {
            parts.Add(Count(use.Others, others));
        }

        if (use.Needs > 0)
        {
            parts.Add(Count(use.Needs, "Need"));
        }

        if (use.Rules > 0)
        {
            parts.Add(Count(use.Rules, "Rule"));
        }

        var sentence = parts.Count == 0
            ? "Nothing uses it yet, so nothing else changes."
            : $"This renames it on {string.Join(", ", parts.Take(parts.Count - 1))}{(parts.Count > 1 ? " and " : "")}{parts[^1]}.";
        return new ListRenamePreview(use.Rules, use.Others, false, sentence);
    }

    private static async Task<List<IdName>> NamesAsync<T>(IQueryable<T> words) where T : class, IConfiguredWord =>
        await words.AsNoTracking().Select(w => new IdName(w.Id, w.Name)).ToListAsync();

    private static string Count(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    private sealed record IdName(int Id, string Name);
}
