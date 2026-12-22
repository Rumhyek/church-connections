using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>What <see cref="WordListSaver"/> needs to know about one list's drafts and words.</summary>
/// <typeparam name="TWord">The entity.</typeparam>
/// <typeparam name="TDraft">The draft the form sends.</typeparam>
/// <param name="Singular">The word for one item, for messages: "Kind", "Reason".</param>
/// <param name="IdOf">The draft's word identifier, or <see langword="null"/> for a word being added.</param>
/// <param name="NameOf">The draft's name.</param>
/// <param name="Problems">Anything else wrong with a draft, for example a new Kind with no picture. Called for every draft.</param>
/// <param name="Create">Makes the entity for a word being added, with everything but its name and place.</param>
/// <param name="Apply">Copies the flags of a draft onto its entity, new or kept.</param>
internal sealed record WordListHooks<TWord, TDraft>(
    string Singular,
    Func<TDraft, int?> IdOf,
    Func<TDraft, string> NameOf,
    Func<TDraft, IEnumerable<string>> Problems,
    Func<TDraft, TWord> Create,
    Action<TWord, TDraft> Apply)
    where TWord : class, IConfiguredWord;

/// <summary>
/// Saves one of the four lists as a single change: the words kept (renamed or with new flags), the words added, and the
/// words left out, which are removed. The same checks apply to every list: a name, no repeated name ignoring case, no word
/// removed while something uses it. Nothing is saved while there is a problem.
/// </summary>
internal static class WordListSaver
{
    /// <summary>Validates the drafts and saves them.</summary>
    /// <typeparam name="TWord">The entity.</typeparam>
    /// <typeparam name="TDraft">The draft.</typeparam>
    /// <param name="context">The context to save through.</param>
    /// <param name="table">The list's table.</param>
    /// <param name="drafts">The list as edited, in order.</param>
    /// <param name="uses">What uses each word now, from <see cref="ListWordUses"/>.</param>
    /// <param name="hooks">How this list differs from the others.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems.</returns>
    public static async Task<SaveListResult> SaveAsync<TWord, TDraft>(
        ChurchConnectionsContext context, DbSet<TWord> table, IReadOnlyList<TDraft> drafts,
        IReadOnlyDictionary<int, WordUse> uses, WordListHooks<TWord, TDraft> hooks, CancellationToken cancellationToken)
        where TWord : class, IConfiguredWord
    {
        var existing = await table.ToListAsync(cancellationToken);
        var problems = new List<string>();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var draft in drafts)
        {
            var name = (hooks.NameOf(draft) ?? "").Trim();
            if (name.Length == 0)
            {
                problems.Add($"Type a name for the {hooks.Singular}.");
            }
            else if (!seen.Add(name))
            {
                problems.Add($"There is already a {hooks.Singular} called \u201c{name}\u201d.");
            }

            if (hooks.IdOf(draft) is { } id && existing.All(w => w.Id != id))
            {
                problems.Add($"\u201c{name}\u201d is no longer on the list.");
            }

            problems.AddRange(hooks.Problems(draft));
        }

        var keptIds = drafts.Select(hooks.IdOf).Where(id => id is not null).Select(id => id!.Value).ToHashSet();
        var removed = existing.Where(w => !keptIds.Contains(w.Id)).ToList();
        foreach (var word in removed.Where(w => uses.TryGetValue(w.Id, out var use) && use.InAnyUse))
        {
            problems.Add($"\u201c{word.Name}\u201d is already in use and cannot be removed.");
        }

        if (problems.Count > 0)
        {
            return new SaveListResult(problems.Distinct().ToList());
        }

        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];
            TWord word;
            if (hooks.IdOf(draft) is { } id)
            {
                word = existing.Single(w => w.Id == id);
            }
            else
            {
                word = hooks.Create(draft);
                table.Add(word);
            }

            word.Name = hooks.NameOf(draft).Trim();
            word.SortOrder = index + 1;
            hooks.Apply(word, draft);
        }

        foreach (var word in removed)
        {
            word.IsDeleted = true;
        }

        await context.SaveChangesAsync(cancellationToken);
        return new SaveListResult([]);
    }
}
