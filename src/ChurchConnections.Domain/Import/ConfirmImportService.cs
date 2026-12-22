using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>Applies an Import in one transaction. See <see cref="IConfirmImportService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="current">The signed-in church and Login.</param>
/// <param name="contexts">Opens a context for the current church.</param>
/// <param name="held">Where the file waits.</param>
/// <param name="time">The clock.</param>
public sealed class ConfirmImportService(
    IAuthorizeActionProcessor authorize,
    IGetCurrentChurchAndLoginProcessor current,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IHoldPendingImportProcessor held,
    TimeProvider time) : IConfirmImportService
{
    /// <inheritdoc />
    public async Task<PastImport> ConfirmAsync(ImportRequest request, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var who = current.Get();
        var pending = ImportHeld.Require(held, current, request.PendingImportId);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var now = time.GetUtcNow();

        // Worked out again from the held file and the directory as it is now, not from the preview the page showed.
        var plan = await ImportPlanner.PlanAsync(context, pending, request, DateOnly.FromDateTime(now.UtcDateTime), cancellationToken);
        if (plan.Refusal is { } refusal)
        {
            throw new InvalidImportException(refusal);
        }

        var run = new ImportRun
        {
            SourceSystem = plan.SourceSystem, RanAt = now, RanByLoginId = who.LoginId ?? throw new NotPermittedException("There is no Login."),
            FileName = pending.FileName, NewCount = plan.NewPersons.Count, ChangedCount = plan.ChangedPersons.Count, NoLongerPresentCount = plan.NoLongerPresent.Count,
        };
        context.ImportRuns.Add(run);

        // A Person still absent keeps their one open flag, now raised by this Import, so "flagged by the last Import" is everyone still missing.
        foreach (var person in plan.NoLongerPresent)
        {
            if (plan.OpenFlagsByPerson.TryGetValue(person.Id, out var flag))
            {
                flag.ImportRun = run;
            }
            else
            {
                context.ImportFlags.Add(new ImportFlag { Person = person, ImportRun = run, Reason = ImportFlagReason.NoLongerInSourceSystem, Description = FlagDescription });
            }
        }

        // A Person the file lists again is back: the flag has done its work.
        foreach (var flag in plan.FlagsToClear)
        {
            flag.ClearedAt = now;
        }

        await RememberMappingAsync(context, plan, pending, cancellationToken);
        await RememberStatusValuesAsync(context, plan, cancellationToken);

        // One save is one database transaction: the Import applies completely or not at all.
        await context.SaveChangesAsync(cancellationToken);
        held.Release(who.ChurchId!.Value, request.PendingImportId);
        return new PastImport(run.Id, DateOnly.FromDateTime(now.UtcDateTime), run.FileName, run.NewCount, run.ChangedCount, run.NoLongerPresentCount);
    }

    /// <summary>What the flag says. The one reason the docs give; see <see cref="ImportFlagReason.NoLongerInSourceSystem"/>.</summary>
    public const string FlagDescription = "No longer in the Source system";

    private static async Task RememberMappingAsync(ChurchConnectionsContext context, ImportPlan plan, PendingImport pending, CancellationToken cancellationToken)
    {
        var remembered = (await context.ImportColumnMappings.Where(m => m.SourceSystemId == plan.SourceSystem.Id).ToListAsync(cancellationToken))
            .ToDictionary(m => m.ColumnName, StringComparer.OrdinalIgnoreCase);
        foreach (var header in pending.Table.Headers)
        {
            var target = plan.TargetOfColumn[header];
            if (!remembered.TryGetValue(header, out var row))
            {
                row = new ImportColumnMapping { SourceSystemId = plan.SourceSystem.Id, ColumnName = header };
                context.ImportColumnMappings.Add(row);
            }

            row.StandardField = target.Kind == ImportTargetKind.StandardField ? target.StandardField : null;
            row.CustomFieldDefinition = plan.CustomFieldOfColumn.GetValueOrDefault(header);
        }
    }

    private static async Task RememberStatusValuesAsync(ChurchConnectionsContext context, ImportPlan plan, CancellationToken cancellationToken)
    {
        var stored = (await context.ImportMembershipStatusValues.Where(v => v.SourceSystemId == plan.SourceSystem.Id).ToListAsync(cancellationToken))
            .ToDictionary(v => v.SourceValue, StringComparer.OrdinalIgnoreCase);
        foreach (var (text, statusId) in plan.StatusValuesToRemember)
        {
            if (stored.TryGetValue(text, out var row))
            {
                row.MembershipStatusId = statusId;
            }
            else
            {
                context.ImportMembershipStatusValues.Add(new ImportMembershipStatusValue { SourceSystemId = plan.SourceSystem.Id, SourceValue = text, MembershipStatusId = statusId });
            }
        }
    }
}
