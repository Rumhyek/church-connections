using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Searches Persons by name for the Visitee search. See <see cref="IFindVisiteeService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="access">Says who is calling.</param>
public sealed class FindVisiteeService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentAccessProcessor access) : IFindVisiteeService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<LogVisitee>> FindAsync(string text, int maximum = 8, CancellationToken cancellationToken = default)
    {
        var caller = await access.RequireAsync(cancellationToken);
        if (!caller.MayLogConnections)
        {
            throw new NotPermittedException("You may not log Connections.");
        }

        var words = (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0 || maximum < 1)
        {
            return [];
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var persons = context.Persons.AsQueryable();
        foreach (var pattern in words.Select(word => "%" + Escape(word) + "%"))
        {
            // Every word has to be in the first or the last name, so "dorothy quarry" tells two Dorothys apart.
            persons = persons.Where(p => EF.Functions.ILike(p.FirstName, pattern, "\\") || EF.Functions.ILike(p.LastName, pattern, "\\"));
        }

        return await persons
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id)
            .Take(maximum)
            .Select(p => new LogVisitee(p.Id, p.FirstName, p.FirstName + " " + p.LastName, p.HouseholdId, p.Household!.Name))
            .ToListAsync(cancellationToken);
    }

    // The characters LIKE treats as wildcards are matched as themselves.
    private static string Escape(string word) => word.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
