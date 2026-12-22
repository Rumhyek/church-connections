using ChurchConnections.Abstractions.Settings;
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

    /// <summary>What the test's database starts with.</summary>
    protected virtual DatabaseTemplate Template => DatabaseTemplate.Empty;

    /// <summary>The clock handed to every context the test opens. It starts at midday UTC on the invented dataset's reference date.</summary>
    protected internal FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

    /// <summary>The test's database.</summary>
    protected TestDatabase Database => database ?? throw new InvalidOperationException("The database is created before the test runs.");

    /// <inheritdoc />
    public async Task InitializeAsync() => database = await PostgresServer.CreateDatabaseAsync(Template);

    /// <inheritdoc />
    public virtual async Task DisposeAsync()
    {
        if (database is not null)
        {
            await database.DisposeAsync();
        }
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
            RoleId = adminRoleId, SecurityStamp = Guid.NewGuid().ToString(), LockoutEnabled = true,
        };
        context.Logins.Add(admin);
        await context.SaveChangesAsync();
        return new TestChurch(this, churchId, admin.Id);
    }
}
