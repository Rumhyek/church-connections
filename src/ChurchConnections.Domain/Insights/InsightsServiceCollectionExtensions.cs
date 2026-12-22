using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ChurchConnections.Domain.Insights;

/// <summary>Registers the Insights page's Services with the host's service collection.</summary>
public static class InsightsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IGetInsightsRulesService"/>, <see cref="IGetRuleInsightsService"/> and
    /// <see cref="IRecordCoverageCountsService"/>. The host must also have called
    /// <see cref="Data.DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> and
    /// <see cref="Data.AccessServiceCollectionExtensions.AddChurchConnectionsAccess"/> and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsInsights(this IServiceCollection services)
    {
        // The Rule Services' loader is shared, so the Rule's sentence and the snapshot are read the same way everywhere.
        services.TryAddScoped<ILoadRuleWorldProcessor, LoadRuleWorldProcessor>();
        services.AddScoped<IGetInsightsRulesService, GetInsightsRulesService>();
        services.AddScoped<IGetRuleInsightsService, GetRuleInsightsService>();
        services.AddScoped<IRecordCoverageCountsService, RecordCoverageCountsService>();
        return services;
    }
}
