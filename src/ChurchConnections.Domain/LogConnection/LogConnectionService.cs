using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Saves one Connection. See <see cref="ILogConnectionService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="authorize">Asks whether the caller may log for this Caregiver and Team.</param>
/// <param name="team">Decides the Team.</param>
/// <param name="apply">Checks and writes the answers.</param>
/// <param name="describe">Says what the Connection satisfied.</param>
/// <param name="time">The clock, for when it was logged.</param>
public sealed class LogConnectionService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    IResolveConnectionTeamProcessor team,
    IApplyConnectionDetailsProcessor apply,
    IDescribeSavedConnectionProcessor describe,
    TimeProvider time) : ILogConnectionService
{
    /// <inheritdoc />
    public async Task<SavedConnection> LogAsync(LogConnectionRequest request, CancellationToken cancellationToken = default)
    {
        var caller = await access.RequireAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var decided = await team.ResolveAsync(context, request, cancellationToken);
        await authorize.RequireLogConnectionAsync(request.CaregiverId, decided.TeamId, cancellationToken);

        if (decided.NeedPersonId is { } needPersonId && !request.VisiteeIds.Contains(needPersonId))
        {
            throw new InvalidConnectionException("A Connection logged from a Need is for the Need's Person.");
        }

        var connection = new Connection
        {
            TeamId = decided.TeamId,
            RuleId = decided.RuleId,
            NeedId = decided.NeedId,
            LoggedByLoginId = caller.LoginId,
            LoggedAt = time.GetUtcNow(),
        };
        await apply.ApplyAsync(context, connection, ConnectionDetails.From(request), caller, keepUnseenMood: false, keepUnseenNote: false, cancellationToken);
        context.Connections.Add(connection);
        await context.SaveChangesAsync(cancellationToken);

        // Only a completed Connection logged from a Need closes it.
        var closed = connection.Outcome == Outcome.Completed ? connection.NeedId : null;
        return await describe.DescribeAsync(connection.Id, closed, null, cancellationToken);
    }
}
