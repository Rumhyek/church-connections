using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// Finds the due row of a Committee Team that a <see cref="CareRowTarget"/> names, and checks that the Team is one. The
/// Assignment Services use it so that an Assignment is only ever made for a row that is on the Care list. The row comes
/// from <see cref="TeamCare"/>, never from a query of its own.
/// </summary>
/// <remarks>Implemented by <see cref="FindDueRowProcessor"/>.</remarks>
public interface IFindDueRowProcessor
{
    /// <summary>Finds a due row.</summary>
    /// <param name="teamId">The Team.</param>
    /// <param name="target">The row named by a page.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The row and the Team's Caregivers in Team order.</returns>
    /// <exception cref="ArgumentException">The Team is not a Committee Team of the church, the target is malformed, or it names no Need, Overdue or Due soon row of the Team.</exception>
    Task<DueRowFound> FindAsync(int teamId, CareRowTarget target, CancellationToken cancellationToken = default);
}

/// <summary>A due row of a Committee Team, with who may be assigned to it.</summary>
/// <param name="Row">The row.</param>
/// <param name="CaregiverIds">The Team's Caregivers in Team order.</param>
public sealed record DueRowFound(CareRow Row, IReadOnlyList<int> CaregiverIds);
