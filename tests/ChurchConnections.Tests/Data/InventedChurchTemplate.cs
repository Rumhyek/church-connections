using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>Loads the invented dataset into a template database. Stub until the dataset's Processor exists.</summary>
internal static class InventedChurchTemplate
{
    public static Task LoadAsync(DbContextOptions<ChurchConnectionsContext> options, DateOnly referenceDate) =>
        throw new NotImplementedException();
}
