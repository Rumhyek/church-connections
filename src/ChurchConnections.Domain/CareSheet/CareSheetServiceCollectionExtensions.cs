using ChurchConnections.Abstractions.CareSheet;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.CareSheet;

/// <summary>Registers the Care sheet Service with the host's service collection.</summary>
public static class CareSheetServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IGetCareSheetService"/>. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/>,
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and
    /// <see cref="Settings.SettingsServiceCollectionExtensions.AddChurchConnectionsSettings"/> (for the Timeline length), and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsCareSheet(this IServiceCollection services)
    {
        services.AddScoped<IGetCareSheetService, GetCareSheetService>();
        return services;
    }
}
