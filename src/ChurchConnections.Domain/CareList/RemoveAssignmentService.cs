using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareList;

/// <summary>Clears an Assignment by ending it, never erasing it. See <see cref="IRemoveAssignmentService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the caller may act for the Team.</param>
/// <param name="rows">Finds the due row.</param>
public sealed class RemoveAssignmentService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    IFindDueRowProcessor rows) : IRemoveAssignmentService
{
    /// <inheritdoc />
    public async Task RemoveAsync(int teamId, CareRowTarget target, CancellationToken cancellationToken = default)
    {
        await authorize.RequireActForTeamAsync(teamId, cancellationToken);
        await rows.FindAsync(teamId, target, cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        foreach (var open in await AssignmentsOf.OpenAsync(context, target, cancellationToken))
        {
            open.IsDeleted = true;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
