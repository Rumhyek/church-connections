using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Searches Persons by name for linking a Login. See <see cref="IFindPersonToLinkService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class FindPersonToLinkService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : IFindPersonToLinkService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<PersonToLink>> FindAsync(string text, int maximum = 8, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        if (PersonNameSearch.Words(text).Count == 0 || maximum < 1)
        {
            return [];
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.Persons
            .WhereNameContainsEveryWord(text)
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id)
            .Take(maximum)
            .Select(p => new PersonToLink(
                p.Id,
                p.FirstName + " " + p.LastName,
                p.Household == null ? null : p.Household.Name,
                context.Logins.Any(l => l.PersonId == p.Id)))
            .ToListAsync(cancellationToken);
    }
}
