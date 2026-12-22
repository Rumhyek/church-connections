using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Retires a Rule by setting <c>IsDeleted</c>, the one soft-delete flag. See <see cref="IRetireRuleService"/>. Its join
/// rows and its Connections are untouched, so it can be brought back as it was and its history stays on every Timeline.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class RetireRuleService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IRetireRuleService
{
    /// <inheritdoc />
    public async Task<bool> RetireAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var rule = await context.Rules.SingleOrDefaultAsync(r => r.Id == ruleId, cancellationToken);
        if (rule is null)
        {
            return false;
        }

        rule.IsDeleted = true;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
