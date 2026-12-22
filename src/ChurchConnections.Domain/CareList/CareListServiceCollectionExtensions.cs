using ChurchConnections.Abstractions.CareList;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.CareList;

/// <summary>Registers the Services of the Care list pages with the host's service collection.</summary>
public static class CareListServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Team chooser, the Committee Care list and the Assignment Services. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsCareList(this IServiceCollection services)
    {
        services.AddScoped<IGetCareListTeamsService, GetCareListTeamsService>();
        services.AddScoped<IFindDueRowProcessor, FindDueRowProcessor>();
        services.AddScoped<IGetCareListService, GetCareListService>();
        services.AddScoped<IMakeAssignmentService, MakeAssignmentService>();
        services.AddScoped<IRemoveAssignmentService, RemoveAssignmentService>();
        return services;
    }
}
