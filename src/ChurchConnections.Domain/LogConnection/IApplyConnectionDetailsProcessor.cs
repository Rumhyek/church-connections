using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// Checks the answers of a Connection and writes them onto it, for a new Connection and for a change alike, so both apply
/// the same rules: at least one Visitee, all of one Household, a date that is not in the future, a Kind and Reason the
/// church has, Mood kept only for a completed Connection of a Kind that offers it, Mood credited as secondhand when the
/// caller is not the Caregiver, and a Note kept only while Notes are on.
/// </summary>
/// <remarks>Implemented by <see cref="ApplyConnectionDetailsProcessor"/>. Used by <see cref="LogConnectionService"/> and <see cref="ChangeConnectionService"/>.</remarks>
public interface IApplyConnectionDetailsProcessor
{
    /// <summary>Checks the answers and writes them onto the Connection, which the caller then saves.</summary>
    /// <param name="context">The context of the operation, which tracks the Connection.</param>
    /// <param name="connection">The Connection, new or tracked with its Visitees.</param>
    /// <param name="details">The answers.</param>
    /// <param name="caller">The caller, whose Person decides whether Mood is secondhand.</param>
    /// <param name="keepUnseenMood">
    /// Whether to leave Mood already on the Connection alone when no faces are sent. True for a change by a caller who may
    /// not see Mood, who cannot be expected to send back what they were never shown.
    /// </param>
    /// <param name="keepUnseenNote">
    /// Whether to leave the Note already on the Connection alone when none is sent. True for a change by a caller who may
    /// not see the Note, who was shown a blank and so cannot send back what they were never shown.
    /// </param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>A task that completes when the Connection holds the answers.</returns>
    /// <exception cref="InvalidConnectionException">The answers cannot be saved as asked.</exception>
    Task ApplyAsync(
        ChurchConnectionsContext context,
        Connection connection,
        ConnectionDetails details,
        CurrentAccess caller,
        bool keepUnseenMood,
        bool keepUnseenNote,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the day treated as today: the church's local day.</summary>
    /// <returns>The day.</returns>
    DateOnly Today();
}

/// <summary>Checks and writes a Connection's answers. See <see cref="IApplyConnectionDetailsProcessor"/>.</summary>
/// <param name="time">The clock. The day it names is the day a date may not pass.</param>
public sealed class ApplyConnectionDetailsProcessor(TimeProvider time) : IApplyConnectionDetailsProcessor
{
    /// <inheritdoc />
    public DateOnly Today() => ChurchDay.Today(time);

    /// <inheritdoc />
    public async Task ApplyAsync(
        ChurchConnectionsContext context,
        Connection connection,
        ConnectionDetails details,
        CurrentAccess caller,
        bool keepUnseenMood,
        bool keepUnseenNote,
        CancellationToken cancellationToken = default)
    {
        var visiteeIds = details.VisiteeIds.Distinct().ToList();
        if (visiteeIds.Count == 0)
        {
            throw new InvalidConnectionException("Choose at least one Visitee.");
        }

        var households = await context.Persons.Where(p => visiteeIds.Contains(p.Id)).Select(p => p.HouseholdId).ToListAsync(cancellationToken);
        if (households.Count != visiteeIds.Count)
        {
            throw new InvalidConnectionException("A Visitee does not exist.");
        }

        if (households.Distinct().Count() > 1)
        {
            throw new InvalidConnectionException("All the Visitees of one Connection must be of one Household.");
        }

        if (details.Date > Today())
        {
            throw new InvalidConnectionException("A Connection cannot be dated in the future.");
        }

        if (!await context.Persons.AnyAsync(p => p.Id == details.CaregiverId, cancellationToken))
        {
            throw new InvalidConnectionException("The Caregiver does not exist.");
        }

        // A Connection keeps the Kind and Reason it already has even after the church retires them, so correcting it never forces a change.
        var kind = await context.Kinds.IncludingDeleted().SingleOrDefaultAsync(k => k.Id == details.KindId, cancellationToken);
        if (kind is null || (kind.IsDeleted && kind.Id != connection.KindId))
        {
            throw new InvalidConnectionException("That Kind is not one the church uses.");
        }

        var reasonUsable = await context.Reasons.IncludingDeleted()
            .AnyAsync(r => r.Id == details.ReasonId && (!r.IsDeleted || r.Id == connection.ReasonId), cancellationToken);
        if (!reasonUsable)
        {
            throw new InvalidConnectionException("That Reason is not one the church uses.");
        }

        foreach (var face in new[] { details.ArrivalFace, details.DepartureFace })
        {
            if (face is < 1 or > 5)
            {
                throw new InvalidConnectionException("A Mood face is from 1 to 5.");
            }
        }

        var notesEnabled = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.NotesEnabled).SingleAsync(cancellationToken);

        connection.CaregiverId = details.CaregiverId;
        connection.Date = details.Date;
        connection.KindId = details.KindId;
        connection.ReasonId = details.ReasonId;
        connection.Outcome = details.Outcome;
        if (!(keepUnseenNote && string.IsNullOrWhiteSpace(details.Note)))
        {
            connection.Note = notesEnabled && !string.IsNullOrWhiteSpace(details.Note) ? details.Note.Trim() : null;
        }

        var moodApplies = details.Outcome == Outcome.Completed && kind.OffersMood;
        if (!moodApplies)
        {
            connection.ArrivalFace = connection.DepartureFace = null;
            connection.MoodEnteredByCaregiver = true;
        }
        else if (!(keepUnseenMood && details.ArrivalFace is null && details.DepartureFace is null))
        {
            // Domain works out who entered it; the client never says. Only faces that actually change are entered by the
            // caller: correcting a date must not relabel a Caregiver's own Mood as someone else's.
            var facesChanged = connection.ArrivalFace != details.ArrivalFace || connection.DepartureFace != details.DepartureFace;
            connection.ArrivalFace = details.ArrivalFace;
            connection.DepartureFace = details.DepartureFace;
            if (facesChanged)
            {
                connection.MoodEnteredByCaregiver = caller.PersonId == details.CaregiverId;
            }
        }

        ReplaceVisitees(context, connection, visiteeIds);
    }

    private static void ReplaceVisitees(ChurchConnectionsContext context, Connection connection, List<int> visiteeIds)
    {
        // Every foreign key is Restrict, so a join row is deleted outright and not left to be orphaned.
        foreach (var gone in connection.Visitees.Where(v => !visiteeIds.Contains(v.PersonId)).ToList())
        {
            connection.Visitees.Remove(gone);
            context.Remove(gone);
        }

        foreach (var personId in visiteeIds.Where(id => connection.Visitees.All(v => v.PersonId != id)))
        {
            connection.Visitees.Add(new ConnectionVisitee { PersonId = personId });
        }
    }
}
