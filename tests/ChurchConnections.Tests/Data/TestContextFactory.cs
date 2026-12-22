using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>
/// An <see cref="IDbContextFactory{TContext}"/> over a test's database for one church, so a Processor or Service that
/// takes the factory can be created the way the host creates it.
/// </summary>
public sealed class TestContextFactory : IDbContextFactory<ChurchConnectionsContext>
{
    private readonly DatabaseTest test;
    private readonly int? churchId;
    private readonly int? loginId;

    public TestContextFactory(DatabaseTest test, int? churchId, int? loginId = null)
    {
        this.test = test;
        this.churchId = churchId;
        this.loginId = loginId;
    }

    public ChurchConnectionsContext CreateDbContext() => test.OpenContext(churchId, loginId);
}
