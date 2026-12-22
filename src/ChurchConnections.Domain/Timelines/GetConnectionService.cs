using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Timelines;

/// <summary>
/// Reads one Connection in full for the Connection detail view. Mood, the Reason and the Note pass through
/// <see cref="FieldAccess"/> for the Connection's Visitees together, and whether the caller may correct it is the very
/// question <see cref="IAuthorizeActionProcessor.MayCorrectConnectionAsync"/> that Change and Remove ask. See
/// <see cref="IGetConnectionService"/>.
/// </summary>
/// <param name="currentAccess">Says there is a current Login.</param>
/// <param name="authorize">Answers whether the caller may correct the Connection.</param>
/// <param name="fieldAccess">Makes the privacy step.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetConnectionService(
    IGetCurrentAccessProcessor currentAccess,
    IAuthorizeActionProcessor authorize,
    IGetFieldAccessProcessor fieldAccess,
    IDbContextFactory<ChurchConnectionsContext> contexts) : IGetConnectionService
{
    /// <inheritdoc />
    public async Task<ConnectionCard?> GetAsync(int connectionId, CancellationToken cancellationToken = default)
    {
        await currentAccess.RequireAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        // A retired Kind, Reason, Team or Person still reads as written, so the whole query lifts the deleted filter and
        // the Connection itself is tested for removal here.
        var found = await context.Connections.AsNoTracking().IncludingDeleted()
            .Where(c => c.Id == connectionId && !c.IsDeleted)
            .Select(c => new
            {
                c.Id,
                c.Date,
                c.Outcome,
                c.CaregiverId,
                c.TeamId,
                c.ArrivalFace,
                c.DepartureFace,
                c.MoodEnteredByCaregiver,
                c.Note,
                KindName = c.Kind!.Name,
                c.Kind.Picture,
                c.Kind.Color,
                CaregiverName = c.Caregiver!.FirstName + " " + c.Caregiver.LastName,
                TeamName = c.Team!.Name,
                ReasonId = c.Reason!.Id,
                ReasonName = c.Reason.Name,
                ReasonIsSensitive = c.Reason.IsSensitive,
                Visitees = c.Visitees
                    .OrderBy(v => v.Person!.LastName).ThenBy(v => v.Person!.FirstName).ThenBy(v => v.PersonId)
                    .Select(v => new ConnectionCardVisitee(v.PersonId, v.Person!.FirstName + " " + v.Person.LastName))
                    .ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);
        var access = scope.For(found.Visitees.Select(v => v.PersonId));

        var mood = access.Mood(found.ArrivalFace, found.DepartureFace, found.MoodEnteredByCaregiver);
        var anchors = mood is null
            ? new Dictionary<int, string>()
            : await context.MoodAnchors.AsNoTracking().ToDictionaryAsync(a => a.Face, a => a.Phrase, cancellationToken);

        ConnectionCardFace? Face(int? face) =>
            face is { } value ? new ConnectionCardFace(value, anchors.GetValueOrDefault(value, "")) : null;

        return new ConnectionCard(
            found.Id,
            found.Date,
            found.KindName,
            found.Picture,
            found.Color,
            found.Outcome,
            found.Visitees,
            found.CaregiverName,
            found.TeamName,
            access.Reason(found.ReasonId, found.ReasonName, found.ReasonIsSensitive),
            Face(mood?.ArrivalFace),
            Face(mood?.DepartureFace),
            mood is { EnteredByCaregiver: false },
            access.Note(found.Note),
            await authorize.MayCorrectConnectionAsync(found.CaregiverId, found.TeamId, cancellationToken));
    }
}
