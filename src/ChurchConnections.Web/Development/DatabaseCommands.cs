using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Development;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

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

    /// <summary>
    /// Creates the first Admin Login from the <c>Access:FirstAdminEmail</c> setting, in the first church, when that church
    /// has no Login. Creates the first church with its default configuration if there is none.
    /// </summary>
    public const string CreateFirstAdmin = "create-first-admin";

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

            case CreateFirstAdmin:
                return await CreateFirstAdminAsync(scope.ServiceProvider);

            default:
                Console.Error.WriteLine($"Unknown command '{args[0]}'. Commands: {Migrate}, {CreateFirstAdmin}, {LoadInventedChurch}.");
                return 1;
        }
    }
    private static async Task<int> CreateFirstAdminAsync(IServiceProvider services)
    {
        var settings = services.GetRequiredService<IOptions<AccessOptions>>().Value;
        if (string.IsNullOrWhiteSpace(settings.FirstAdminEmail))
        {
            Console.Error.WriteLine("Nothing created: set Access:FirstAdminEmail to the first Admin's email address.");
            return 1;
        }

        var options = services.GetRequiredService<DbContextOptions<ChurchConnectionsContext>>();
        var time = services.GetRequiredService<TimeProvider>();

        int churchId;
        await using (var context = ChurchConnectionsContext.ForChurch(options, null, null, time))
        {
            // The church is the scope itself, so the lookup is unscoped by nature.
            var existing = await context.Churches.OrderBy(c => c.Id).Select(c => (int?)c.Id).FirstOrDefaultAsync();
            if (existing is { } found)
            {
                churchId = found;
            }
            else
            {
                var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
                churchId = await new CreateChurchWithDefaultsProcessor(options, time).CreateAsync(settings.FirstChurchName, today);
                Console.WriteLine($"Created the church '{settings.FirstChurchName}' (church {churchId}) with its default configuration.");
            }
        }

        var outcome = await services.GetRequiredService<ICreateFirstAdminProcessor>().CreateAsync(churchId, settings.FirstAdminEmail);
        Console.WriteLine(outcome switch
        {
            FirstAdminOutcome.Created => $"Created the first Admin Login for church {churchId}. Sign in with that email address.",
            FirstAdminOutcome.AlreadyHasLogin => $"Church {churchId} already has a Login, so nothing was created.",
            _ => "Nothing created: no email is configured.",
        });
        return 0;
    }
}
