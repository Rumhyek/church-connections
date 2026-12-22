namespace ChurchConnections.Abstractions.Import;

/// <summary>What Home and the Settings list show of the Import: its age against the reminder, and how many Persons it flagged.</summary>
/// <param name="DaysSinceLastImport">Whole days since the last Import, or <see langword="null"/> when none has been done.</param>
/// <param name="ReminderDays">The age, in days, after which the Admin is reminded.</param>
/// <param name="IsPastReminder">Whether it is time for an Import: the last one is older than <paramref name="ReminderDays"/>, or there has not been one.</param>
/// <param name="FlaggedCount">How many Persons the last Import flagged and nobody has cleared.</param>
public sealed record ImportStatus(int? DaysSinceLastImport, int ReminderDays, bool IsPastReminder, int FlaggedCount);
