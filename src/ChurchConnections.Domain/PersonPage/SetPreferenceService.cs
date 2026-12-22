using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Sets or clears a Person's Preference. See <see cref="ISetPreferenceService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller coordinates a Team or is an Admin.</param>
public sealed class SetPreferenceService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : ISetPreferenceService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> SetAsync(int personId, PreferenceKind? kind, int? namedCaregiverId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeCircumstanceOrPreferenceAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        if (!await context.Persons.AnyAsync(p => p.Id == personId, cancellationToken))
        {
            return PersonEditOutcome.NotFound;
        }

        var existing = await context.Preferences.SingleOrDefaultAsync(p => p.PersonId == personId, cancellationToken);
        if (kind is null)
        {
            // "No preference" is no row, not a fourth kind.
            if (existing is not null)
            {
                context.Preferences.Remove(existing);
                await context.SaveChangesAsync(cancellationToken);
            }

            return PersonEditOutcome.Done;
        }

        int? named = null;
        if (kind == PreferenceKind.NamedCaregiver)
        {
            var isCaregiver = namedCaregiverId is { } id && id != personId
                && await context.TeamCaregivers.AnyAsync(c => c.PersonId == id, cancellationToken);
            if (!isCaregiver)
            {
                return PersonEditOutcome.NotACaregiver;
            }

            named = namedCaregiverId;
        }

        if (existing is null)
        {
            context.Preferences.Add(new Preference { PersonId = personId, Kind = kind.Value, NamedCaregiverId = named });
        }
        else
        {
            existing.Kind = kind.Value;
            existing.NamedCaregiverId = named;
        }

        await context.SaveChangesAsync(cancellationToken);
        return PersonEditOutcome.Done;
    }
}
