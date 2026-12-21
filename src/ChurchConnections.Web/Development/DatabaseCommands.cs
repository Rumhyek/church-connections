using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Development;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Web.Development;

/// <summary>
/// The explicit commands that change the database, run as <c>dotnet run --project src/ChurchConnections.Web -- migrate</c>.
/// Nothing here runs when the application starts: schema changes are deliberate (ADR 0009, architecture.md).
/// </summary>
public static class DatabaseCommands
{
    /// <summary>Applies every migration that has not been applied. Creates the database if it does not exist.</summary>
    public const string Migrate = "migrate";

    /// <summary>Loads the invented church into a migrated database. Development only.</summary>
    public const string LoadInventedChurch = "load-invented-church";

    /// <summary>Runs a command if the arguments name one.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="app">The built application, used for its services and environment.</param>
    /// <returns>The process exit code, or <see langword="null"/> when no command was named and the application should start.</returns>
    public static async Task<int?> RunAsync(string[] args, WebApplication app)
    {
        if (args.Length == 0)
        {
            return null;
        }

        await using var scope = app.Services.CreateAsyncScope();
        switch (args[0])
        {
            case Migrate:
                await using (var context = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<ChurchConnectionsContext>>().CreateDbContextAsync())
                {
                    await context.Database.MigrateAsync();
                }

                Console.WriteLine("The database is up to date.");
                return 0;

            case LoadInventedChurch:
                if (!app.Environment.IsDevelopment())
                {
                    Console.Error.WriteLine("The invented church is loaded only in development.");
                    return 1;
                }

                var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<ChurchConnectionsContext>>();
                var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
                var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
                var churches = await new LoadInventedChurchProcessor(options, time).LoadAsync(today);
                Console.WriteLine($"Loaded the invented church (church {churches.ChurchId}) and a second one (church {churches.SecondChurchId}), placed around {today:yyyy-MM-dd}.");
                return 0;

            default:
                Console.Error.WriteLine($"Unknown command '{args[0]}'. Commands: {Migrate}, {LoadInventedChurch}.");
                return 1;
        }
    }
}
