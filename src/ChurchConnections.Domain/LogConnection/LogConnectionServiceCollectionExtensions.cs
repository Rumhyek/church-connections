using ChurchConnections.Abstractions.LogConnection;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Registers the Services and Processors of Log a Connection with the host's service collection.</summary>
public static class LogConnectionServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Log a Connection Services and their Processors. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/>, and registered a
    /// <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsLogConnection(this IServiceCollection services)
    {
        services.AddScoped<IResolveConnectionTeamProcessor, ResolveConnectionTeamProcessor>();
        services.AddScoped<IApplyConnectionDetailsProcessor, ApplyConnectionDetailsProcessor>();
        services.AddScoped<IDescribeSavedConnectionProcessor, DescribeSavedConnectionProcessor>();

        services.AddScoped<IGetLogChoicesProcessor, GetLogChoicesProcessor>();
        services.AddScoped<IGetLogPrefillProcessor, GetLogPrefillProcessor>();
        services.AddScoped<IGetYourDueVisiteesProcessor, GetYourDueVisiteesProcessor>();

        services.AddScoped<IGetLogConnectionFormService, GetLogConnectionFormService>();
        services.AddScoped<IFindVisiteeService, FindVisiteeService>();
        services.AddScoped<ILogConnectionService, LogConnectionService>();
        services.AddScoped<IChangeConnectionService, ChangeConnectionService>();
        services.AddScoped<IRemoveConnectionService, RemoveConnectionService>();
        return services;
    }
}
