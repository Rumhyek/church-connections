using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Builds the Log form. See <see cref="IGetLogConnectionFormService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="authorize">Asks whether the caller may correct a Connection.</param>
/// <param name="fieldAccess">Says what the caller may see of a Visitee's Reason, Mood and Note.</param>
/// <param name="load">Loads the church's data for the rules module.</param>
/// <param name="apply">Says which day is today.</param>
/// <param name="choices">Builds the lists.</param>
/// <param name="prefill">Decides the starting answers.</param>
/// <param name="due">Lists the caller's own due Persons.</param>
public sealed class GetLogConnectionFormService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    IGetFieldAccessProcessor fieldAccess,
    ILoadCareSnapshotProcessor load,
    IApplyConnectionDetailsProcessor apply,
    IGetLogChoicesProcessor choices,
    IGetLogPrefillProcessor prefill,
    IGetYourDueVisiteesProcessor due) : IGetLogConnectionFormService
{
    /// <inheritdoc />
    public async Task<LogConnectionForm> GetAsync(LogStart start, CancellationToken cancellationToken = default)
    {
        var caller = await access.RequireAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        if (start.ConnectionId is { } connectionId)
        {
            return await GetForCorrectionAsync(context, caller, scope, connectionId, cancellationToken);
        }

        if (!caller.MayLogConnections)
        {
            throw new NotPermittedException("You may not log Connections.");
        }

        var today = apply.Today();
        var care = await load.LoadAsync(cancellationToken);
        var source = await prefill.FindSourceAsync(context, care, today, caller, start, cancellationToken);
        if (source is null)
        {
            var empty = await choices.GetAsync(context, caller, scope.ForRoleAlone().SensitiveInFull, null, null, cancellationToken);
            return new LogConnectionForm(empty, null, await due.GetAsync(context, care, today, caller.PersonId, cancellationToken), today);
        }

        var lists = await choices.GetAsync(context, caller, scope.For(source.PersonId).SensitiveInFull, null, null, cancellationToken);
        return new LogConnectionForm(lists, await prefill.BuildAsync(context, source, lists, care, today, caller, cancellationToken), [], today);
    }

    private async Task<LogConnectionForm> GetForCorrectionAsync(
        ChurchConnectionsContext context, CurrentAccess caller, FieldAccessScope scope, int connectionId, CancellationToken cancellationToken)
    {
        var connection = await context.Connections.Include(c => c.Visitees).SingleOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new InvalidConnectionException("That Connection does not exist.");
        await authorize.RequireCorrectConnectionAsync(connection.CaregiverId, connection.TeamId, cancellationToken);

        var visiteeIds = connection.Visitees.Select(v => v.PersonId).Order().ToList();
        var seen = scope.For(visiteeIds);
        var lists = await choices.GetAsync(context, caller, seen.SensitiveInFull, connection.KindId, connection.ReasonId, cancellationToken);

        var (visitee, others) = await GetLogPrefillProcessor.GetHouseholdAsync(context, visiteeIds[0], cancellationToken);
        var teamsByCaregiver = await choices.GetTeamsByCaregiverAsync(context, cancellationToken);
        var teamIsFixed = connection.RuleId is not null || connection.NeedId is not null;
        var teamChoices = teamIsFixed ? [] : (teamsByCaregiver.GetValueOrDefault(connection.CaregiverId) ?? []).ToList();
        if (!teamIsFixed && teamChoices.All(t => t.TeamId != connection.TeamId))
        {
            teamChoices.Add(new LogTeamChoice(connection.TeamId, await context.Teams.IncludingDeleted().Where(t => t.Id == connection.TeamId).Select(t => t.Name).SingleAsync(cancellationToken)));
        }

        // Mood and Note go through the same privacy as everywhere: what the caller may not see is blank, not guessed.
        var mood = seen.Mood(connection.ArrivalFace, connection.DepartureFace, connection.MoodEnteredByCaregiver);
        var form = new LogPrefill(
            visitee, others, visiteeIds.Where(id => id != visitee.PersonId).ToList(), connection.CaregiverId, connection.KindId, connection.Date,
            connection.ReasonId, connection.Outcome, mood?.ArrivalFace, mood?.DepartureFace, seen.Note(connection.Note),
            connection.RuleId, connection.NeedId, connection.TeamId, teamIsFixed, teamChoices, connection.Id);
        return new LogConnectionForm(lists, form, [], apply.Today());
    }
}
