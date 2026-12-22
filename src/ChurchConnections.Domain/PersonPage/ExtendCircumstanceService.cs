using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Extends a temporary Circumstance's review date. See <see cref="IExtendCircumstanceService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller coordinates a Team or is an Admin.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class ExtendCircumstanceService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    TimeProvider time) : IExtendCircumstanceService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> ExtendAsync(int circumstanceId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeCircumstanceOrPreferenceAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var today = PersonPageClock.Today(time);
        var circumstance = await context.Circumstances.SingleOrDefaultAsync(c => c.Id == circumstanceId, cancellationToken);
        if (circumstance is null || circumstance.StartDate > today || (circumstance.EndDate is { } ended && ended < today))
        {
            return PersonEditOutcome.NotFound;
        }

        if (circumstance.ReviewDate is not { } review)
        {
            return PersonEditOutcome.NotTemporary;
        }

        var type = await context.CircumstanceTypes.IncludingDeleted().SingleAsync(t => t.Id == circumstance.CircumstanceTypeId, cancellationToken);
        circumstance.ReviewDate = CircumstanceReviews.ExtendedReviewDate(review, today, type.DefaultReviewDays ?? GetPersonService.FallbackExtendDays);
        await context.SaveChangesAsync(cancellationToken);
        return PersonEditOutcome.Done;
    }
}
