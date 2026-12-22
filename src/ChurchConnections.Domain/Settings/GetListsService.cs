using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets the four lists the Lists section shows. See <see cref="IGetListsService"/>. What uses a word comes from <see cref="ListWordUses"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetListsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IGetListsService
{
    /// <inheritdoc />
    public async Task<ListsOverview> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var kindUses = await ListWordUses.OfKindsAsync(context, cancellationToken);
        var reasonUses = await ListWordUses.OfReasonsAsync(context, cancellationToken);
        var statusUses = await ListWordUses.OfMembershipStatusesAsync(context, cancellationToken);
        var typeUses = await ListWordUses.OfCircumstanceTypesAsync(context, cancellationToken);

        var kinds = await context.Kinds.AsNoTracking().OrderBy(k => k.SortOrder).ThenBy(k => k.Id).ToListAsync(cancellationToken);
        var reasons = await context.Reasons.AsNoTracking().OrderBy(r => r.SortOrder).ThenBy(r => r.Id).ToListAsync(cancellationToken);
        var statuses = await context.MembershipStatuses.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync(cancellationToken);
        var types = await context.CircumstanceTypes.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToListAsync(cancellationToken);

        return new ListsOverview(
            kinds.Select(k => { var u = Use(kindUses, k.Id); return new KindWord(k.Id, k.Name, k.Picture, k.Color, u.Rules, u.Others, !u.InAnyUse); }).ToList(),
            reasons.Select(r => { var u = Use(reasonUses, r.Id); return new ReasonWord(r.Id, r.Name, r.IsSensitive, u.Rules, u.Others, u.Needs, !u.InAnyUse); }).ToList(),
            statuses.Select(s => { var u = Use(statusUses, s.Id); return new MembershipStatusWord(s.Id, s.Name, s.CountsAsActive, u.Rules, u.Others, !u.InAnyUse); }).ToList(),
            types.Select(t => { var u = Use(typeUses, t.Id); return new CircumstanceTypeWord(t.Id, t.Name, t.IsTemporary, t.DefaultReviewDays, t.IsSensitive, u.Rules, u.Others, !u.InAnyUse); }).ToList());
    }

    private static WordUse Use(IReadOnlyDictionary<int, WordUse> uses, int id) => uses.TryGetValue(id, out var use) ? use : WordUse.None;
}
