namespace ChurchConnections.Abstractions.Import;

/// <summary>One column found in the uploaded file, with where the remembered mapping sends it.</summary>
/// <param name="Name">The column's name as the file spells it.</param>
/// <param name="Target">Where it goes: the remembered target, the starting mapping's guess, or <see cref="ImportTarget.DoNotBringIn"/> for a column not seen before.</param>
/// <param name="IsNew">Whether the app has not seen this column before. A new column is left out unless the Admin chooses to bring it in.</param>
public sealed record ImportColumn(string Name, ImportTarget Target, bool IsNew);

/// <summary>One place a column may go, for the choice shown beside it.</summary>
/// <param name="Target">The target.</param>
/// <param name="Label">What to call it, for example "First name" or "A new Custom field".</param>
public sealed record ImportTargetOption(ImportTarget Target, string Label);

/// <summary>One Membership status a value of the file may land on.</summary>
/// <param name="Id">The Membership status's identifier.</param>
/// <param name="Name">The church's word for it.</param>
public sealed record ImportStatusOption(int Id, string Name);

/// <summary>What <see cref="IReadImportFileService"/> found in the uploaded file.</summary>
/// <param name="PendingImportId">Names the held file in the next calls. <see langword="null"/> when <paramref name="Problem"/> is set.</param>
/// <param name="FileName">The file's name.</param>
/// <param name="RowCount">How many data rows the file has.</param>
/// <param name="Columns">The file's columns in order, each with its target.</param>
/// <param name="TargetOptions">Every place a column may go: the standard fields, each existing Custom field, a new Custom field, and "Do not bring in".</param>
/// <param name="StatusOptions">The church's Membership statuses, for the values of the file the Import does not recognise.</param>
/// <param name="Problem">Why the file cannot be used, in plain words, or <see langword="null"/> when it can.</param>
public sealed record ImportFileRead(
    string? PendingImportId,
    string FileName,
    int RowCount,
    IReadOnlyList<ImportColumn> Columns,
    IReadOnlyList<ImportTargetOption> TargetOptions,
    IReadOnlyList<ImportStatusOption> StatusOptions,
    string? Problem);
