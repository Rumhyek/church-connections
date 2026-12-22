using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Raises a Need for a Person. See <see cref="IRaiseNeedService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller may act for the Need's Team.</param>
/// <param name="currentAccess">Says which Login raises it.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class RaiseNeedService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    IGetCurrentAccessProcessor currentAccess,
    TimeProvider time) : IRaiseNeedService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> RaiseAsync(int personId, string text, int teamId, int reasonId, CancellationToken cancellationToken = default)
    {
        // Asked first and for the Team named, so a Coordinator who names a Team they do not coordinate is refused
        // whatever else is wrong with the call. An Admin passes and then meets the checks below.
        await authorize.RequireActForTeamAsync(teamId, cancellationToken);
        var caller = await currentAccess.RequireAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(text) || teamId <= 0 || reasonId <= 0)
        {
            return PersonEditOutcome.Incomplete;
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var exists = await context.Persons.AnyAsync(p => p.Id == personId, cancellationToken)
            && await context.Teams.AnyAsync(t => t.Id == teamId, cancellationToken)
            && await context.Reasons.AnyAsync(r => r.Id == reasonId, cancellationToken);
        if (!exists)
        {
            return PersonEditOutcome.NotFound;
        }

        context.Needs.Add(new Need
        {
            PersonId = personId,
            TeamId = teamId,
            ReasonId = reasonId,
            Text = text.Trim(),
            RaisedOn = PersonPageClock.Today(time),
            RaisedByLoginId = caller.LoginId,
        });
        await context.SaveChangesAsync(cancellationToken);
        return PersonEditOutcome.Done;
    }
}
