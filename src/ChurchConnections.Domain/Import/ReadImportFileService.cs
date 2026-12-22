using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>Reads the uploaded file and applies the remembered mapping. See <see cref="IReadImportFileService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="current">The signed-in church.</param>
/// <param name="contexts">Opens a context for the current church.</param>
/// <param name="held">Where the file waits for the preview.</param>
public sealed class ReadImportFileService(
    IAuthorizeActionProcessor authorize,
    IGetCurrentChurchAndLoginProcessor current,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IHoldPendingImportProcessor held) : IReadImportFileService
{
    /// <inheritdoc />
    public async Task<ImportFileRead> ReadAsync(string fileName, byte[] content, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var (table, problem) = ImportCsv.Read(fileName, content);
        var options = await OptionsAsync(context, cancellationToken);
        var statuses = await context.MembershipStatuses.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .Select(s => new ImportStatusOption(s.Id, s.Name)).ToListAsync(cancellationToken);
        if (table is null)
        {
            return new ImportFileRead(null, fileName, 0, [], options, statuses, problem);
        }

        var sourceSystemId = await context.SourceSystems.OrderBy(s => s.Id).Select(s => s.Id).FirstAsync(cancellationToken);
        var remembered = (await context.ImportColumnMappings.AsNoTracking().Where(m => m.SourceSystemId == sourceSystemId).ToListAsync(cancellationToken))
            .ToDictionary(m => m.ColumnName, StringComparer.OrdinalIgnoreCase);
        var liveCustomFields = (await context.CustomFieldDefinitions.AsNoTracking().Select(d => d.Id).ToListAsync(cancellationToken)).ToHashSet();

        var columns = new List<ImportColumn>();
        foreach (var header in table.Headers)
        {
            if (remembered.TryGetValue(header, out var mapping))
            {
                // Both targets empty is "do not bring in", remembered so the column is not offered as new again.
                var target = mapping.StandardField is { } standard ? ImportTarget.Standard(standard)
                    : mapping.CustomFieldDefinitionId is { } custom && liveCustomFields.Contains(custom) ? ImportTarget.Custom(custom)
                    : ImportTarget.DoNotBringIn;
                columns.Add(new ImportColumn(header, target, false));
            }
            else if (StarterImportMapping.Guess(header) is { } guess)
            {
                columns.Add(new ImportColumn(header, ImportTarget.Standard(guess), false));
            }
            else
            {
                columns.Add(new ImportColumn(header, ImportTarget.DoNotBringIn, true));
            }
        }

        var churchId = current.Get().ChurchId ?? throw new NotPermittedException("There is no church to import into.");
        var id = held.Hold(new PendingImport(churchId, fileName, table));
        return new ImportFileRead(id, fileName, table.Rows.Count, columns, options, statuses, null);
    }

    /// <summary>Every place a column may go.</summary>
    private static async Task<IReadOnlyList<ImportTargetOption>> OptionsAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var options = Enum.GetValues<StandardImportField>().Select(f => new ImportTargetOption(ImportTarget.Standard(f), ImportWords.For(f))).ToList();
        var custom = await context.CustomFieldDefinitions.AsNoTracking().OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync(cancellationToken);
        options.AddRange(custom.Select(d => new ImportTargetOption(ImportTarget.Custom(d.Id), $"Custom field: {d.Name}")));
        options.Add(new ImportTargetOption(ImportTarget.NewCustomField, "A new Custom field"));
        options.Add(new ImportTargetOption(ImportTarget.DoNotBringIn, "Do not bring in"));
        return options;
    }
}
