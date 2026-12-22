using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Brings a retired Rule back by clearing <c>IsDeleted</c>. See <see cref="IRestoreRuleService"/>. Every part of the Rule is as it was.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class RestoreRuleService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IRestoreRuleService
{
    /// <inheritdoc />
    public async Task<bool> RestoreAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var rule = await context.Rules.IncludingDeleted().SingleOrDefaultAsync(r => r.Id == ruleId && r.IsDeleted, cancellationToken);
        if (rule is null)
        {
            return false;
        }

        rule.IsDeleted = false;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
