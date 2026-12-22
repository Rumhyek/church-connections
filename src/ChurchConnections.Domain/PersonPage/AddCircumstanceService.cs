using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Adds a Circumstance to a Person. See <see cref="IAddCircumstanceService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller coordinates a Team or is an Admin.</param>
/// <param name="fieldAccess">Says which Circumstance types the caller may name for the Person.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class AddCircumstanceService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    IGetFieldAccessProcessor fieldAccess,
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

        // A type the caller may not name for this Person is not found, as if it did not exist: refusing it differently from
        // an unknown type would confirm it is Sensitive.
        var access = (await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken)).For(personId);
        if (!access.MayNameCircumstanceType(type.IsSensitive))
        {
            return PersonEditOutcome.NotFound;
        }

        var alreadyHeld = await context.Circumstances.AnyAsync(
            c => c.PersonId == personId && c.CircumstanceTypeId == circumstanceTypeId && c.StartDate <= today && (c.EndDate == null || c.EndDate >= today),
            cancellationToken);
        if (alreadyHeld)
        {
            // Only a caller who can see the Circumstance is told the Person has it. Anyone else is answered as if it had
            // been added, so a hidden Circumstance cannot be found by trying to add it.
            return access.Circumstance(type.Id, type.Name, type.IsSensitive) is { IsReplacement: false }
                ? PersonEditOutcome.AlreadyHeld
                : PersonEditOutcome.Done;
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
