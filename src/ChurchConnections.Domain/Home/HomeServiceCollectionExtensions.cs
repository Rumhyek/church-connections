using ChurchConnections.Abstractions.Home;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.Home;

/// <summary>Registers the Service of the Home page with the host's service collection.</summary>
public static class HomeServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IGetHomeService"/>. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsHome(this IServiceCollection services)
    {
        services.AddScoped<IGetHomeService, GetHomeService>();
        return services;
    }
}
