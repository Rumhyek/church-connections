using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Replaces the answers of a saved Connection. See <see cref="IChangeConnectionService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="authorize">Asks whether the caller may correct the Connection and log for its new Caregiver.</param>
/// <param name="apply">Checks and writes the answers.</param>
/// <param name="describe">Says what the change did to the Teams' lists and to a Need.</param>
/// <param name="fieldAccess">Says whether the caller may see the Connection's Mood.</param>
public sealed class ChangeConnectionService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    IApplyConnectionDetailsProcessor apply,
    IDescribeSavedConnectionProcessor describe,
    IGetFieldAccessProcessor fieldAccess) : IChangeConnectionService
{
    /// <inheritdoc />
    public async Task<SavedConnection> ChangeAsync(ChangeConnectionRequest request, CancellationToken cancellationToken = default)
    {
        var caller = await access.RequireAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var connection = await context.Connections.Include(c => c.Visitees)
            .SingleOrDefaultAsync(c => c.Id == request.ConnectionId, cancellationToken)
            ?? throw new InvalidConnectionException("That Connection does not exist.");

        // Who may change it is decided by who made it and the Team it was made for, as they were before the change.
        await authorize.RequireCorrectConnectionAsync(connection.CaregiverId, connection.TeamId, cancellationToken);

        var teamIsFixed = connection.RuleId is not null || connection.NeedId is not null;
        var teamId = teamIsFixed ? connection.TeamId : request.TeamId ?? connection.TeamId;
        var recordedFor = request.CaregiverId != connection.CaregiverId || teamId != connection.TeamId;
        if (recordedFor)
        {
            // A new Caregiver or Team is checked as a new log would be. Leaving both alone is never refused for the
            // Caregiver having since left the Team.
            await authorize.RequireLogConnectionAsync(request.CaregiverId, teamId, cancellationToken);
            if (!teamIsFixed)
            {
                await ResolveConnectionTeamProcessor.RequireCaregiverOnTeamAsync(context, request.CaregiverId, teamId, cancellationToken);
            }
        }

        if (connection.NeedId is { } needId)
        {
            var needPersonId = await context.Needs.Where(n => n.Id == needId).Select(n => n.PersonId).SingleAsync(cancellationToken);
            if (!request.VisiteeIds.Contains(needPersonId))
            {
                throw new InvalidConnectionException("A Connection logged from a Need is for the Need's Person.");
            }
        }

        var seen = (await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken)).For(connection.Visitees.Select(v => v.PersonId));
        var mayReadMood = seen.CanSee(BuiltInField.Mood);
        var mayReadNote = seen.CanSee(BuiltInField.Note);
        var before = connection.Outcome;

        connection.TeamId = teamId;
        await apply.ApplyAsync(context, connection, ConnectionDetails.From(request), caller, keepUnseenMood: !mayReadMood, keepUnseenNote: !mayReadNote, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // A Need is closed by a completed Connection logged from it and by nothing else, so a change that makes or unmakes
        // such a Connection is the only change that closes or reopens one.
        int? closed = connection.NeedId is not null && before != Outcome.Completed && connection.Outcome == Outcome.Completed ? connection.NeedId : null;
        int? mayReopen = connection.NeedId is not null && before == Outcome.Completed && connection.Outcome != Outcome.Completed ? connection.NeedId : null;
        return await describe.DescribeAsync(connection.Id, closed, mayReopen, cancellationToken);
    }
}
