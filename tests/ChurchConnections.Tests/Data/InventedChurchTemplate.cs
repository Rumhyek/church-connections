using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Development;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace ChurchConnections.Tests.Data;

/// <summary>Loads the invented dataset into a template database, once per test run, with a clock fixed to the reference date.</summary>
internal static class InventedChurchTemplate
{
    public static Task LoadAsync(DbContextOptions<ChurchConnectionsContext> options, DateOnly referenceDate)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(referenceDate.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));
        return new LoadInventedChurchProcessor(options, clock).LoadAsync(referenceDate);
    }
}
