using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Access;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.CareSheet;
using ChurchConnections.Domain.Home;
using ChurchConnections.Domain.Households;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.MyVisits;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.PersonPage;
using ChurchConnections.Domain.Timelines;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace ChurchConnections.Tests.Data;

/// <summary>
/// The base for a test that needs a real PostgreSQL. Every test gets its own database, copied from a template in a
/// fraction of a second, so tests never see each other's rows and may run in parallel.
/// </summary>
/// <remarks>
/// Override <see cref="Template"/> to start from the invented dataset instead of an empty schema. Use
/// <see cref="Context"/> to open a context for a church and Login, the way a Service would, and
/// <see cref="Clock"/> to control the time audit entries are stamped with. Nothing here mocks Domain: tests drive the real
/// context, and later the real Services, against the real database.
/// </remarks>
public abstract class DatabaseTest : IAsyncLifetime
{
    private TestDatabase? database;
    private readonly List<ServiceProvider> hostProviders = [];

    /// <summary>What the test's database starts with.</summary>
    protected virtual DatabaseTemplate Template => DatabaseTemplate.Empty;

    /// <summary>The clock handed to every context the test opens. It starts at midday UTC on the invented dataset's reference date.</summary>
    protected internal FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Every email the Services tried to send.</summary>
    protected RecordingEmail Email { get; } = new();

    /// <summary>Changes the access options a test's Services see, before the first Service is made.</summary>
    protected Action<AccessOptions>? ConfigureAccess { get; set; }

    /// <summary>The test's database.</summary>
    protected TestDatabase Database => database ?? throw new InvalidOperationException("The database is created before the test runs.");

    /// <inheritdoc />
    public async Task InitializeAsync() => database = await PostgresServer.CreateDatabaseAsync(Template);

    /// <inheritdoc />
    public virtual async Task DisposeAsync()
    {
        foreach (var provider in hostProviders)
        {
            await provider.DisposeAsync();
        }

        if (database is not null)
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// Makes a scope holding every Service the host registers, over the test's database, for the church and Login given, with
    /// the test's <see cref="Clock"/> and <see cref="Email"/>. Pass none for a request nobody has signed in to. This is the one
    /// composition the Service tests share, so a Service gaining a dependency needs no change to any test base.
    /// </summary>
    /// <param name="churchId">The current church, or <see langword="null"/> for none.</param>
    /// <param name="loginId">The current Login, or <see langword="null"/> for none.</param>
    /// <returns>A scope the test asks for Services; the test disposes of it with the provider when it ends.</returns>
    protected IServiceProvider ServicesFor(int? churchId, int? loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(churchId, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsSettings();
        services.AddChurchConnectionsLogConnection();
        services.AddChurchConnectionsPersonPage();
        services.AddChurchConnectionsCareList();
        services.AddChurchConnectionsHome();
        services.AddChurchConnectionsMyVisits();
        services.AddChurchConnectionsCareSheet();
        services.AddChurchConnectionsPeople();
        services.AddChurchConnectionsTimelines();
        services.AddChurchConnectionsHouseholds();
        services.AddChurchConnectionsInsights();
        services.Configure<AccessOptions>(options => ConfigureAccess?.Invoke(options));
        var provider = services.BuildServiceProvider();
        hostProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Opens a context for one church and Login. Pass no church to see what a request with no church sees.</summary>
    /// <param name="churchId">The current church, or <see langword="null"/> for none.</param>
    /// <param name="loginId">The current Login, or <see langword="null"/> for none.</param>
    /// <returns>A new context the test disposes.</returns>
    protected ChurchConnectionsContext Context(int? churchId, int? loginId = null) => OpenContext(churchId, loginId);

    /// <summary>Opens a context for one church and Login. The same as <see cref="Context"/>, for helpers outside the test class.</summary>
    /// <param name="churchId">The current church, or <see langword="null"/> for none.</param>
    /// <param name="loginId">The current Login, or <see langword="null"/> for none.</param>
    /// <returns>A new context the caller disposes.</returns>
    internal ChurchConnectionsContext OpenContext(int? churchId, int? loginId = null) =>
        ChurchConnectionsContext.ForChurch(Database.Options, churchId, loginId, Clock);

    /// <summary>
    /// Creates a church with its default configuration and one Admin Login. The church is invented, and small enough that
    /// a test adds only the Persons, Teams and Connections it needs, through the returned <see cref="TestChurch"/>.
    /// </summary>
    /// <param name="name">The church's name.</param>
    /// <returns>The church, ready to use.</returns>
    protected async Task<TestChurch> NewChurchAsync(string name = "Invented Church")
    {
        var processor = new CreateChurchWithDefaultsProcessor(Database.Options, Clock);
        var churchId = await processor.CreateAsync(name, DateOnly.FromDateTime(Clock.GetUtcNow().UtcDateTime));

        await using var context = OpenContext(churchId);
        var adminRoleId = await context.Roles.Where(r => r.BuiltIn == BuiltInRole.Admin).Select(r => r.Id).SingleAsync();
        var admin = new Login
        {
            UserName = "admin@example.org", NormalizedUserName = "ADMIN@EXAMPLE.ORG", Email = "admin@example.org", NormalizedEmail = "ADMIN@EXAMPLE.ORG",
            RoleId = adminRoleId, SecurityStamp = Guid.NewGuid().ToString(), LockoutEnabled = true, LastSignedInAt = Clock.GetUtcNow(),
        };
        context.Logins.Add(admin);
        await context.SaveChangesAsync();
        return new TestChurch(this, churchId, admin.Id);
    }
}
