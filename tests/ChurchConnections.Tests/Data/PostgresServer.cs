using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace ChurchConnections.Tests.Data;

/// <summary>Which prepared database a test starts from.</summary>
public enum DatabaseTemplate
{
    /// <summary>The schema with every migration applied and nothing else: no church, no rows other than the seeded lookup tables.</summary>
    Empty,

    /// <summary>The empty schema plus the invented dataset: the invented church, and a second small one to prove the church filter.</summary>
    InventedChurch,
}

/// <summary>
/// One PostgreSQL container for the whole test run, started the first time a test needs it and removed when the run
/// ends. It is the same locally and in the workflow: nothing is installed and nothing is declared in the workflow.
/// </summary>
/// <remarks>
/// Speed comes from templates. Each template is built once per run, by applying the migrations and then loading
/// whatever the template contains. Each test then gets its own database made with <c>CREATE DATABASE ... TEMPLATE</c>,
/// which copies the files and takes a fraction of a second, so tests are isolated and can run in parallel. Tests use it
/// through <see cref="DatabaseTest"/>.
/// </remarks>
public static class PostgresServer
{
    private static readonly SemaphoreSlim StartLock = new(1, 1);
    private static readonly Dictionary<DatabaseTemplate, Task> Templates = [];
    private static PostgreSqlContainer? container;
    private static int databaseCounter;

    /// <summary>The reference date the invented dataset is placed against in the <see cref="DatabaseTemplate.InventedChurch"/> template.</summary>
    public static DateOnly InventedReferenceDate { get; } = new(2026, 12, 20);

    /// <summary>Creates a new, empty-of-tests database copied from a template.</summary>
    /// <param name="template">What the database starts with.</param>
    /// <returns>The new database's name and connection string.</returns>
    public static async Task<TestDatabase> CreateDatabaseAsync(DatabaseTemplate template)
    {
        await StartAsync();
        await TemplateReady(template);

        var name = $"test_{Interlocked.Increment(ref databaseCounter)}_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(AdminConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{name}\" TEMPLATE \"{TemplateName(template)}\"";
            await command.ExecuteNonQueryAsync();
        }

        return new TestDatabase(name, ConnectionStringFor(name));
    }

    /// <summary>Drops a database made by <see cref="CreateDatabaseAsync"/>.</summary>
    /// <param name="database">The database to drop.</param>
    internal static async Task DropAsync(TestDatabase database)
    {
        // Only this database's pool is cleared: ClearAllPools would also close the admin pool and the pools of every test
        // running in parallel, and each of those reopens a socket, which exhausts the machine's ephemeral ports.
        // DROP DATABASE ... WITH (FORCE) ends any server-side connections to the database itself.
        ClearPool(database.ConnectionString);
        await using var connection = new NpgsqlConnection(AdminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{database.Name}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }

    private static string AdminConnectionString => ConnectionStringFor("postgres");

    private static string ConnectionStringFor(string database) =>
        new NpgsqlConnectionStringBuilder(container!.GetConnectionString()) { Database = database, Pooling = true, MaxPoolSize = 20 }.ConnectionString;

    private static string TemplateName(DatabaseTemplate template) => $"template_{template.ToString().ToLowerInvariant()}";

    private static async Task StartAsync()
    {
        if (container is not null)
        {
            return;
        }

        await StartLock.WaitAsync();
        try
        {
            if (container is null)
            {
                var started = new PostgreSqlBuilder("postgres:17-alpine").Build();
                await started.StartAsync();
                container = started;
            }
        }
        finally
        {
            StartLock.Release();
        }
    }

    private static async Task TemplateReady(DatabaseTemplate template)
    {
        Task build;
        await StartLock.WaitAsync();
        try
        {
            if (!Templates.TryGetValue(template, out build!))
            {
                build = BuildTemplateAsync(template);
                Templates[template] = build;
            }
        }
        finally
        {
            StartLock.Release();
        }

        await build;
    }

    private static async Task BuildTemplateAsync(DatabaseTemplate template)
    {
        var name = TemplateName(template);
        await using (var connection = new NpgsqlConnection(AdminConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{name}\"";
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = ConnectionStringFor(name);
        var options = new DbContextOptionsBuilder<ChurchConnectionsContext>().UseNpgsql(connectionString).Options;
        await using (var context = new ChurchConnectionsContext(options, new FixedChurchAndLoginProcessor(ChurchAndLogin.None), TimeProvider.System))
        {
            await context.Database.MigrateAsync();
        }

        if (template == DatabaseTemplate.InventedChurch)
        {
            await InventedChurchTemplate.LoadAsync(options, InventedReferenceDate);
        }

        // CREATE DATABASE ... TEMPLATE needs the template to have no open connections. Clear only the template's pool.
        ClearPool(connectionString);
    }

    private static void ClearPool(string connectionString)
    {
        using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }
}
