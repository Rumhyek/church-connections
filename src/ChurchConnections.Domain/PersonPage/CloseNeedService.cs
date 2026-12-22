using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Closes an open Need by hand. See <see cref="ICloseNeedService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="snapshots">Loads the data the rules module needs to say whether the Need is open.</param>
/// <param name="authorize">Asks whether the caller may act for the Need's Team.</param>
/// <param name="currentAccess">Says which Login closes it.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class CloseNeedService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IAuthorizeActionProcessor authorize,
    IGetCurrentAccessProcessor currentAccess,
    TimeProvider time) : ICloseNeedService
{
    /// <inheritdoc />
    public async Task<PersonEditOutcome> CloseAsync(int needId, CancellationToken cancellationToken = default)
    {
        var caller = await currentAccess.RequireAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var need = await context.Needs.SingleOrDefaultAsync(n => n.Id == needId, cancellationToken);
        if (need is null)
        {
            // Nothing to say who the Team is, so only an Admin may learn the Need does not exist.
            await authorize.RequireChangeSettingsAsync(cancellationToken);
            return PersonEditOutcome.NotFound;
        }

        await authorize.RequireActForTeamAsync(need.TeamId, cancellationToken);

        // Whether a Need is open is the rules module's answer: a completed Connection logged from it closes it too.
        var today = PersonPageClock.Today(time);
        var (snapshot, _) = await snapshots.LoadAsync(cancellationToken);
        if (CareNeeds.OpenNeeds(snapshot, today).All(n => n.Id != needId))
        {
            return PersonEditOutcome.NotFound;
        }

        need.ClosedOn = today;
        need.ClosedByLoginId = caller.LoginId;
        await context.SaveChangesAsync(cancellationToken);
        return PersonEditOutcome.Done;
    }
}
