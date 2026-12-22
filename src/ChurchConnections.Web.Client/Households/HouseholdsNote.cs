using ChurchConnections.Abstractions.Households;

namespace ChurchConnections.Web.Client.Households;

/// <summary>
/// The note at the top of the page after a flow changed something, or failed to: what was done, and the changes that
/// undo it. It lives only on the page and is lost on leaving; the audit table is the lasting record.
/// </summary>
/// <param name="Text">What was done, in a sentence.</param>
/// <param name="Undo">The changes that put every Household the flow touched back as it was, passed to <see cref="IChangeStandingAssignmentsService"/>. Empty when there is nothing to undo, as after Undo itself.</param>
/// <param name="IsProblem">Whether the note says something went wrong, such as another person changing a Household first.</param>
public sealed record HouseholdsNote(string Text, IReadOnlyList<StandingChange> Undo, bool IsProblem = false);
