using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Adds a Circumstance to a Person. See <see cref="IAddCircumstanceService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller coordinates a Team or is an Admin.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class AddCircumstanceService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    TimeProvider time) : IAddCircumstanceService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> AddAsync(int personId, int circumstanceTypeId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeCircumstanceOrPreferenceAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var today = PersonPageClock.Today(time);
        if (!await context.Persons.AnyAsync(p => p.Id == personId, cancellationToken))
        {
            return PersonEditOutcome.NotFound;
        }

        var type = await context.CircumstanceTypes.SingleOrDefaultAsync(t => t.Id == circumstanceTypeId, cancellationToken);
        if (type is null)
        {
            return PersonEditOutcome.NotFound;
        }

        var alreadyHeld = await context.Circumstances.AnyAsync(
            c => c.PersonId == personId && c.CircumstanceTypeId == circumstanceTypeId && c.StartDate <= today && (c.EndDate == null || c.EndDate >= today),
            cancellationToken);
        if (alreadyHeld)
        {
            return PersonEditOutcome.AlreadyHeld;
        }

        context.Circumstances.Add(new Circumstance
        {
            PersonId = personId,
            CircumstanceTypeId = circumstanceTypeId,
            StartDate = today,
            ReviewDate = type.IsTemporary && type.DefaultReviewDays is { } days ? today.AddDays(days) : null,
        });
        await context.SaveChangesAsync(cancellationToken);
        return PersonEditOutcome.Done;
    }
}
