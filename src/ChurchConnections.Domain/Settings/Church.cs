namespace ChurchConnections.Domain.Settings;

/// <summary>
/// A congregation. The one entity that is not church-scoped: it is the scope. All churches share one database
/// (ADR 0008). Holds the church's own settings. Audited, so a change to a setting, such as a Fine tuning value, is written to the audit table with the value before and after.
/// </summary>
public class Church : Data.IAuditedRecord
{
    /// <summary>The church's identifier, carried as <see cref="Data.IChurchScoped.ChurchId"/> by every row of its data.</summary>
    public int Id { get; set; }

    /// <summary>The church's name.</summary>
    public required string Name { get; set; }

    /// <summary>How many months a Timeline shows: 6, 12, 18 or 24. Default 12.</summary>
    public int TimelineMonths { get; set; } = 12;

    /// <summary>How many days old the last Import may be before an Admin is reminded to import again. Default 30.</summary>
    public int ImportReminderDays { get; set; } = 30;

    /// <summary>Whether a Connection may carry a note. Off by default, so pastoral confidences are not recorded until the church chooses to.</summary>
    public bool NotesEnabled { get; set; }

    /// <summary>The church's Fine tuning values, each starting at its default.</summary>
    public FineTuningValues FineTuning { get; set; } = FineTuningValues.Defaults;
}
