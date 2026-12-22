using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Saves the Membership statuses list. See <see cref="ISaveMembershipStatusesService"/>. A rename changes the one row, so
/// anything that refers to the status by identifier, such as the Import's mapping, still reaches it.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveMembershipStatusesService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveMembershipStatusesService
{
    /// <inheritdoc />
    public async Task<SaveListResult> SaveAsync(IReadOnlyList<MembershipStatusDraft> statuses, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var uses = await ListWordUses.OfMembershipStatusesAsync(context, cancellationToken);

        return await WordListSaver.SaveAsync(
            context, context.MembershipStatuses, statuses, uses,
            new WordListHooks<MembershipStatus, MembershipStatusDraft>(
                "Membership status", d => d.Id, d => d.Name, _ => [],
                d => new MembershipStatus { Name = d.Name },
                (word, d) => word.CountsAsActive = d.CountsAsActive),
            cancellationToken);
    }
}
