using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>Says what an Import would do and writes nothing. See <see cref="IPreviewImportService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="current">The signed-in church.</param>
/// <param name="contexts">Opens a context for the current church.</param>
/// <param name="held">Where the file waits.</param>
/// <param name="time">The clock.</param>
public sealed class PreviewImportService(
    IAuthorizeActionProcessor authorize,
    IGetCurrentChurchAndLoginProcessor current,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IHoldPendingImportProcessor held,
    TimeProvider time) : IPreviewImportService
{
    /// <inheritdoc />
    public async Task<ImportPreview> PreviewAsync(ImportRequest request, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var pending = ImportHeld.Require(held, current, request.PendingImportId);

        // The context plans over tracked entities and is never saved: dropping it is what makes this a preview.
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var plan = await ImportPlanner.PlanAsync(context, pending, request, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), cancellationToken);

        return new ImportPreview(
            plan.Problem,
            plan.NewPersons.Select(n => new ImportNewPerson(n.Name)).ToList(),
            plan.ChangedPersons.Select(c => new ImportChangedPerson(c.Person.Id, $"{c.Person.FirstName} {c.Person.LastName}", c.ChangedFields)).ToList(),
            plan.NoLongerPresent.Select(p => new ImportMissingPerson(p.Id, $"{p.FirstName} {p.LastName}")).ToList(),
            plan.UnusableRows.OrderBy(r => r.RowNumber).ToList(),
            plan.UnplacedStatusValues);
    }
}

/// <summary>Finds the held file for the current church, or says it is gone.</summary>
internal static class ImportHeld
{
    /// <summary>Finds a held file.</summary>
    /// <param name="held">Where files wait.</param>
    /// <param name="current">The signed-in church.</param>
    /// <param name="id">The held file's identifier.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidImportException">The file is gone, has expired, or is another church's.</exception>
    public static PendingImport Require(IHoldPendingImportProcessor held, IGetCurrentChurchAndLoginProcessor current, string id) =>
        (current.Get().ChurchId is { } churchId ? held.Find(churchId, id) : null)
        ?? throw new InvalidImportException("The file is no longer held. Choose it again to start over.");
}
