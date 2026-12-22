using ChurchConnections.Abstractions.Households;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.Households;

/// <summary>Registers the Households page's Services with the host's service collection.</summary>
public static class HouseholdsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Households Services. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsHouseholds(this IServiceCollection services)
    {
        services.AddScoped<ILoadStandingTeamProcessor, LoadStandingTeamProcessor>();
        services.AddScoped<IGetStandingAssignmentsService, GetStandingAssignmentsService>();
        services.AddScoped<IProposeStandingAssignmentsService, ProposeStandingAssignmentsService>();
        services.AddScoped<IGetKeptStandingAssignmentCountService, GetKeptStandingAssignmentCountService>();
        services.AddScoped<IChangeStandingAssignmentsService, ChangeStandingAssignmentsService>();
        return services;
    }
}
