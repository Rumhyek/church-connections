using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Ends a Person's Circumstance. See <see cref="IEndCircumstanceService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller coordinates a Team or is an Admin.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class EndCircumstanceService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    TimeProvider time) : IEndCircumstanceService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> EndAsync(int circumstanceId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeCircumstanceOrPreferenceAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var today = PersonPageClock.Today(time);
        var circumstance = await context.Circumstances.SingleOrDefaultAsync(c => c.Id == circumstanceId, cancellationToken);
        if (circumstance is null || (circumstance.EndDate is { } ended && ended < today))
        {
            return PersonEditOutcome.NotFound;
        }

        // The end date is the last day the Circumstance was in force, and the rules module counts that whole day. So
        // "ended as of today" is yesterday: from today the Person no longer has it and the Rules that select on it stop
        // covering them. One added today and ended today gets an end date before its start, which is an empty band.
        circumstance.EndDate = today.AddDays(-1);
        await context.SaveChangesAsync(cancellationToken);
        return PersonEditOutcome.Done;
    }
}
