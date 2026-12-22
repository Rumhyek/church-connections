using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>The Team a Connection is made for, and the Rule or Need that decided it.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="RuleId">The Rule the Team came from, or <see langword="null"/>.</param>
/// <param name="NeedId">The Need the Team came from, or <see langword="null"/>.</param>
/// <param name="NeedPersonId">The Need's Person, when the Team came from a Need.</param>
public sealed record ConnectionTeam(int TeamId, int? RuleId, int? NeedId, int? NeedPersonId);

/// <summary>
/// Decides the Team a new Connection is made for. Logged from a Rule or a Need it is that Rule's or Need's Team and any
/// Team sent is ignored. Logged from neither, the Team sent must be one the Caregiver is on.
/// </summary>
/// <remarks>Implemented by <see cref="ResolveConnectionTeamProcessor"/>. Used by <see cref="LogConnectionService"/>.</remarks>
public interface IResolveConnectionTeamProcessor
{
    /// <summary>Decides the Team.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Team and where it came from.</returns>
    /// <exception cref="InvalidConnectionException">Both a Rule and a Need were named, one does not exist, or there is no usable Team.</exception>
    Task<ConnectionTeam> ResolveAsync(ChurchConnectionsContext context, LogConnectionRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Decides the Team of a new Connection. See <see cref="IResolveConnectionTeamProcessor"/>.</summary>
public sealed class ResolveConnectionTeamProcessor : IResolveConnectionTeamProcessor
{
    /// <inheritdoc />
    public async Task<ConnectionTeam> ResolveAsync(ChurchConnectionsContext context, LogConnectionRequest request, CancellationToken cancellationToken = default)
    {
        if (request.RuleId is not null && request.NeedId is not null)
        {
            throw new InvalidConnectionException("A Connection is logged from a Rule or from a Need, not both.");
        }

        if (request.NeedId is { } needId)
        {
            var need = await context.Needs.Where(n => n.Id == needId).Select(n => new { n.TeamId, n.PersonId }).SingleOrDefaultAsync(cancellationToken)
                ?? throw new InvalidConnectionException("That Need does not exist.");
            return new ConnectionTeam(need.TeamId, null, needId, need.PersonId);
        }

        if (request.RuleId is { } ruleId)
        {
            var teamId = await context.Rules.Where(r => r.Id == ruleId).Select(r => (int?)r.TeamId).SingleOrDefaultAsync(cancellationToken)
                ?? throw new InvalidConnectionException("That Rule does not exist.");
            return new ConnectionTeam(teamId, ruleId, null, null);
        }

        if (request.TeamId is not { } chosen)
        {
            throw new InvalidConnectionException("Choose the Team the Connection was made for.");
        }

        await RequireCaregiverOnTeamAsync(context, request.CaregiverId, chosen, cancellationToken);
        return new ConnectionTeam(chosen, null, null, null);
    }

    /// <summary>Refuses a Team the Caregiver is not on.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="caregiverId">The Caregiver.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>A task that completes if the Caregiver is on the Team.</returns>
    /// <exception cref="InvalidConnectionException">The Caregiver is not on the Team.</exception>
    public static async Task RequireCaregiverOnTeamAsync(ChurchConnectionsContext context, int caregiverId, int teamId, CancellationToken cancellationToken)
    {
        var on = await context.TeamCaregivers.AnyAsync(c => c.TeamId == teamId && c.PersonId == caregiverId, cancellationToken);
        if (!on)
        {
            throw new InvalidConnectionException("The Caregiver is not on that Team.");
        }
    }
}
