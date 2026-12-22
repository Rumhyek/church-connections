using ChurchConnections.Abstractions.MyVisits;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.MyVisits;

/// <summary>Registers the My visits Service with the host's service collection.</summary>
public static class MyVisitsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IGetMyVisitsService"/>. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and registered a <see cref="TimeProvider"/>.
    /// Saving a visit from a row uses <see cref="Abstractions.LogConnection.ILogConnectionService"/>, registered by
    /// <c>AddChurchConnectionsLogConnection</c>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsMyVisits(this IServiceCollection services)
    {
        services.AddScoped<IGetMyVisitsService, GetMyVisitsService>();
        return services;
    }
}
