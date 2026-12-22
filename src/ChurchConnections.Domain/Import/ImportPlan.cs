using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Import;

/// <summary>A Person the file would change, held by the context, with what differs.</summary>
/// <param name="Person">The Person, already carrying the new values in the context that planned it.</param>
/// <param name="ChangedFields">The names of the fields that differ.</param>
internal sealed record PlannedChange(Person Person, IReadOnlyList<string> ChangedFields);

/// <summary>
/// What an Import would do, worked out by <see cref="ImportPlanner"/>. The entities in it belong to the context that
/// planned it and already hold the new values: <see cref="IPreviewImportService"/> reads the plan and never saves that
/// context, and <see cref="IConfirmImportService"/> adds the rest and saves it once.
/// </summary>
internal sealed class ImportPlan
{
    /// <summary>Why the Import cannot go on at all, or <see langword="null"/>.</summary>
    public string? Problem { get; init; }

    /// <summary>The Source system the Import is into.</summary>
    public required SourceSystem SourceSystem { get; init; }

    /// <summary>Persons the file adds, in file order, with the name the file gives them.</summary>
    public List<(Person Person, string Name)> NewPersons { get; } = [];

    /// <summary>Persons the file changes.</summary>
    public List<PlannedChange> ChangedPersons { get; } = [];

    /// <summary>Persons the file no longer lists.</summary>
    public List<Person> NoLongerPresent { get; } = [];

    /// <summary>Open "no longer in the Source system" flags of Persons the file lists again. They are cleared when the Import is confirmed.</summary>
    public List<ImportFlag> FlagsToClear { get; } = [];

    /// <summary>Open "no longer in the Source system" flags by Person, for each Person still absent.</summary>
    public Dictionary<int, ImportFlag> OpenFlagsByPerson { get; } = [];

    /// <summary>Rows that cannot be used.</summary>
    public List<ImportUnusableRow> UnusableRows { get; } = [];

    /// <summary>Status texts that land on no Membership status.</summary>
    public List<string> UnplacedStatusValues { get; } = [];

    /// <summary>
    /// Status texts that landed on a Membership status by its name or by the Admin's choice, to be remembered by foreign key so
    /// they keep landing there after the status is renamed.
    /// </summary>
    public Dictionary<string, int> StatusValuesToRemember { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The Custom fields this Import creates, by the column that becomes each.</summary>
    public Dictionary<string, CustomFieldDefinition> NewCustomFields { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The Custom field each column goes into, existing or new, by column name.</summary>
    public Dictionary<string, CustomFieldDefinition> CustomFieldOfColumn { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The columns' targets as the Admin left them, by column name.</summary>
    public Dictionary<string, ImportTarget> TargetOfColumn { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the Import may be confirmed.</summary>
    public bool CanConfirm => Problem is null && UnusableRows.Count == 0 && UnplacedStatusValues.Count == 0;

    /// <summary>Says in plain words what stops the Import, or <see langword="null"/>.</summary>
    public string? Refusal =>
        Problem
        ?? (UnusableRows.Count > 0 ? $"{UnusableRows.Count} {(UnusableRows.Count == 1 ? "row cannot" : "rows cannot")} be used. Fix the file and upload it again." : null)
        ?? (UnplacedStatusValues.Count > 0 ? "Choose a Membership status for each status text the Import did not recognise." : null);
}
