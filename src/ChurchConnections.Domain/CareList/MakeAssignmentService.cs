using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// Makes an Assignment. An Assignment already open for the row is ended, not erased, in the same save, so the history
/// keeps who was going and the audit table records both changes. See <see cref="IMakeAssignmentService"/>.
/// </summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller may act for the Team.</param>
/// <param name="access">Says which Login is calling.</param>
/// <param name="rows">Finds the due row.</param>
/// <param name="time">The clock.</param>
public sealed class MakeAssignmentService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    IGetCurrentAccessProcessor access,
    IFindDueRowProcessor rows,
    TimeProvider time) : IMakeAssignmentService
{
    /// <inheritdoc />
    public async Task MakeAsync(int teamId, CareRowTarget target, int caregiverId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireActForTeamAsync(teamId, cancellationToken);
        var now = await access.RequireAsync(cancellationToken);

        var found = await rows.FindAsync(teamId, target, cancellationToken);
        if (!found.CaregiverIds.Contains(caregiverId))
        {
            throw new ArgumentException("The Caregiver is not on the Team.", nameof(caregiverId));
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        foreach (var open in await AssignmentsOf.OpenAsync(context, target, cancellationToken))
        {
            open.IsDeleted = true;
        }

        context.Assignments.Add(new Assignment
        {
            CaregiverId = caregiverId,
            RuleId = target.RuleId,
            PersonId = target.PersonId,
            HouseholdId = target.HouseholdId,
            NeedId = target.NeedId,
            MadeOn = CareListDay.Today(time),
            MadeByLoginId = now.LoginId,
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
