using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Logins and Roles section: "7 Logins, 3 Roles".</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetLoginsAndRolesSectionSummaryProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.LoginsAndRoles;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var logins = await context.Logins.CountAsync(cancellationToken);
        var roles = await context.Roles.CountAsync(cancellationToken);
        return new SettingsSectionSummary(Section, $"{Count(logins, "Login", "Logins")}, {Count(roles, "Role", "Roles")}", false);
    }

    private static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";
}
