using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.Data;

/// <summary>Registers Domain with the host's service collection.</summary>
public static class DomainServiceCollectionExtensions
{
    /// <summary>
    /// Registers the database: a scoped <see cref="IDbContextFactory{TContext}"/> for <see cref="ChurchConnectionsContext"/>,
    /// so each Service operation creates its own short-lived context that reads the scoped
    /// <see cref="IGetCurrentChurchAndLoginProcessor"/> the host registers, and the Processor that loads the rules
    /// module's snapshot (<see cref="RulesModule.ILoadCareSnapshotProcessor"/>).
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <param name="connectionString">The PostgreSQL connection string.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsDomain(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<ChurchConnectionsContext>(
            options => options.UseNpgsql(connectionString), ServiceLifetime.Scoped);
        services.AddScoped<RulesModule.ILoadCareSnapshotProcessor, RulesModule.LoadCareSnapshotProcessor>();
        return services;
    }
}
