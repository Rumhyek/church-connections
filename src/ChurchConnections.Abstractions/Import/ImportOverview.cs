namespace ChurchConnections.Abstractions.Import;

/// <summary>One Import that was done.</summary>
/// <param name="ImportId">The Import's identifier.</param>
/// <param name="On">The day it was applied.</param>
/// <param name="FileName">The name of the file, or <see langword="null"/> when none was kept.</param>
/// <param name="NewCount">How many Persons it added.</param>
/// <param name="ChangedCount">How many Persons it changed.</param>
/// <param name="NoLongerPresentCount">How many Persons it found no longer in the Source system and flagged.</param>
public sealed record PastImport(int ImportId, DateOnly On, string? FileName, int NewCount, int ChangedCount, int NoLongerPresentCount);

/// <summary>Where the Import section stands: the Source system, how old the last Import is, the reminder, and every past Import.</summary>
/// <param name="SourceSystemName">The Source system, for example "ShelbyNext Membership".</param>
/// <param name="LastImportOn">The day of the last Import, or <see langword="null"/> when none has been done.</param>
/// <param name="DaysSinceLastImport">Whole days since it, or <see langword="null"/> when none has been done.</param>
/// <param name="ReminderDays">The age, in days, after which the Admin is reminded.</param>
/// <param name="IsReminderDue">Whether it is time for an Import: the last one is older than <paramref name="ReminderDays"/>, or there has not been one.</param>
/// <param name="DaysUntilNextReminder">When the reminder is not due yet, how many days until it comes. <see langword="null"/> when it is due or there has been no Import.</param>
/// <param name="PastImports">Every Import, newest first.</param>
public sealed record ImportOverview(
    string SourceSystemName,
    DateOnly? LastImportOn,
    int? DaysSinceLastImport,
    int ReminderDays,
    bool IsReminderDue,
    int? DaysUntilNextReminder,
    IReadOnlyList<PastImport> PastImports);
