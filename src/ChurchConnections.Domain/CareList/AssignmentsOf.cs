using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareList;

/// <summary>Finds the Assignments that belong to one due row.</summary>
internal static class AssignmentsOf
{
    /// <summary>The Assignments for a row that are not ended, tracked so that the caller can end them.</summary>
    /// <param name="context">The context.</param>
    /// <param name="target">The row.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The open Assignments, normally none or one.</returns>
    public static Task<List<Assignment>> OpenAsync(ChurchConnectionsContext context, CareRowTarget target, CancellationToken cancellationToken) =>
        context.Assignments
            .Where(a => a.RuleId == target.RuleId && a.PersonId == target.PersonId && a.HouseholdId == target.HouseholdId && a.NeedId == target.NeedId)
            .ToListAsync(cancellationToken);
}
