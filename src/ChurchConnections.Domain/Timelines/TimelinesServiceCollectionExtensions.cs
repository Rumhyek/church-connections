using ChurchConnections.Abstractions.Timelines;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.Timelines;

/// <summary>Registers the Services of the Timelines page and the Connection detail view with the host's service collection.</summary>
public static class TimelinesServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IGetTimelineSetsService"/>, <see cref="IGetTimelinesService"/> and
    /// <see cref="IGetConnectionService"/>. The host must also have registered a <see cref="TimeProvider"/>, called
    /// <c>AddChurchConnectionsDomain</c> and <c>AddChurchConnectionsAccess</c>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsTimelines(this IServiceCollection services)
    {
        services.AddScoped<ILoadTimelineSetResolverProcessor, LoadTimelineSetResolverProcessor>();
        services.AddScoped<IGetTimelineSetsService, GetTimelineSetsService>();
        services.AddScoped<IGetTimelinesService, GetTimelinesService>();
        services.AddScoped<IGetConnectionService, GetConnectionService>();
        return services;
    }
}
