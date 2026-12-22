using ChurchConnections.Abstractions.People;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.People;

/// <summary>Registers the Services of the People page with the host's service collection.</summary>
public static class PeopleServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IGetPeopleListService"/> and <see cref="IGetPeopleFiltersService"/> with the Processor they share.
    /// The host must also have called <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsPeople(this IServiceCollection services)
    {
        services.AddScoped<ILoadPeopleDirectoryProcessor, LoadPeopleDirectoryProcessor>();
        services.AddScoped<IGetPeopleListService, GetPeopleListService>();
        services.AddScoped<IGetPeopleFiltersService, GetPeopleFiltersService>();
        return services;
    }
}
