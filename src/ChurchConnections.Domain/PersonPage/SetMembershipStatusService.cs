using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Sets a Person's Membership status. See <see cref="ISetMembershipStatusService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="time">The clock, for the day the status is set.</param>
public sealed class SetMembershipStatusService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    TimeProvider time) : ISetMembershipStatusService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> SetAsync(int personId, int membershipStatusId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var person = await context.Persons.SingleOrDefaultAsync(p => p.Id == personId, cancellationToken);
        if (person is null || !await context.MembershipStatuses.AnyAsync(s => s.Id == membershipStatusId, cancellationToken))
        {
            return PersonEditOutcome.NotFound;
        }

        if (person.MembershipStatusId != membershipStatusId)
        {
            // The day it was set is one of the three dates that say when a Rule began covering the Person (ADR 0011).
            person.MembershipStatusId = membershipStatusId;
            person.MembershipStatusSetOn = PersonPageClock.Today(time);
            await context.SaveChangesAsync(cancellationToken);
        }

        return PersonEditOutcome.Done;
    }
}
