using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// Lets <c>dotnet ef</c> create the context to scaffold and apply migrations without starting the host. It reads the
/// connection string from the <c>CHURCHCONNECTIONS_DB</c> environment variable and otherwise uses a local development
/// database.
/// </summary>
public sealed class ChurchConnectionsContextFactory : IDesignTimeDbContextFactory<ChurchConnectionsContext>
{
    /// <summary>The environment variable that holds the connection string for design-time commands.</summary>
    public const string ConnectionStringVariable = "CHURCHCONNECTIONS_DB";

    /// <summary>The local development database used when the variable is not set.</summary>
    public const string DevelopmentConnectionString =
        "Host=localhost;Port=5432;Database=churchconnections;Username=postgres;Password=postgres";

    /// <inheritdoc />
    public ChurchConnectionsContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? DevelopmentConnectionString;
        var options = new DbContextOptionsBuilder<ChurchConnectionsContext>().UseNpgsql(connectionString).Options;
        return new ChurchConnectionsContext(options, new FixedChurchAndLoginProcessor(ChurchAndLogin.None), TimeProvider.System);
    }
}
