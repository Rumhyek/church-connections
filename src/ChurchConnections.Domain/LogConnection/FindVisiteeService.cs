using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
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

        if (PersonNameSearch.Words(text).Count == 0 || maximum < 1)
        {
            return [];
        }

        // The same name search as the People page, so the two never disagree.
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var persons = context.Persons.WhereNameContainsEveryWord(text);

        return await persons
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id)
            .Take(maximum)
            .Select(p => new LogVisitee(p.Id, p.FirstName, p.FirstName + " " + p.LastName, p.HouseholdId, p.Household!.Name))
            .ToListAsync(cancellationToken);
    }
}
