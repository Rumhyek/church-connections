namespace ChurchConnections.Abstractions.Import;

/// <summary>Where the Admin left one column of the file.</summary>
/// <param name="ColumnName">The column's name as the file spells it.</param>
/// <param name="Target">Where it goes.</param>
public sealed record ImportColumnChoice(string ColumnName, ImportTarget Target);

/// <summary>The Membership status the Admin chose for one text of the file the Import did not recognise.</summary>
/// <param name="SourceValue">The Source system's text, as the preview showed it. An empty cell is the empty string.</param>
/// <param name="MembershipStatusId">The Membership status it lands on.</param>
public sealed record ImportStatusChoice(string SourceValue, int MembershipStatusId);

/// <summary>What the Admin has decided so far, handed to <see cref="IPreviewImportService"/> and <see cref="IConfirmImportService"/>.</summary>
/// <param name="PendingImportId">The held file, from <see cref="ImportFileRead.PendingImportId"/>.</param>
/// <param name="Columns">Where each column goes, as the Admin left the mapping table.</param>
/// <param name="StatusChoices">The Membership status chosen for each value the preview could not place. Empty when none was asked for.</param>
public sealed record ImportRequest(
    string PendingImportId,
    IReadOnlyList<ImportColumnChoice> Columns,
    IReadOnlyList<ImportStatusChoice> StatusChoices);
