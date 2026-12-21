using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>A database made for one test from a template, dropped when the test ends.</summary>
/// <param name="Name">The database's name on the shared server.</param>
/// <param name="ConnectionString">How to connect to it.</param>
public sealed record TestDatabase(string Name, string ConnectionString) : IAsyncDisposable
{
    /// <summary>The context options that point at this database.</summary>
    public DbContextOptions<ChurchConnectionsContext> Options { get; } =
        new DbContextOptionsBuilder<ChurchConnectionsContext>().UseNpgsql(ConnectionString).Options;

    /// <inheritdoc />
    public async ValueTask DisposeAsync() => await PostgresServer.DropAsync(this);
}
