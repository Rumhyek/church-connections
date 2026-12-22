namespace ChurchConnections.Abstractions.Import;

/// <summary>A Person the file would add.</summary>
/// <param name="Name">First and last name as the file gives them.</param>
public sealed record ImportNewPerson(string Name);

/// <summary>A Person the file would change.</summary>
/// <param name="PersonId">The Person's identifier here, for the link to their page.</param>
/// <param name="Name">Their name as held now.</param>
/// <param name="ChangedFields">The names of the fields that differ, for example "Phone" and "Address".</param>
public sealed record ImportChangedPerson(int PersonId, string Name, IReadOnlyList<string> ChangedFields);

/// <summary>A Person the file no longer lists.</summary>
/// <param name="PersonId">The Person's identifier here, for the link to their page.</param>
/// <param name="Name">Their name.</param>
public sealed record ImportMissingPerson(int PersonId, string Name);

/// <summary>A row of the file that cannot be used.</summary>
/// <param name="RowNumber">The row's line in the file as a spreadsheet counts it: the header is row 1, the first Person row 2.</param>
/// <param name="Reason">Why, in plain words.</param>
public sealed record ImportUnusableRow(int RowNumber, string Reason);

/// <summary>What an Import would do. Nothing in the directory has changed when this is shown.</summary>
/// <param name="Problem">A reason the Import cannot go on at all, such as no column mapped to the person ID, or <see langword="null"/>.</param>
/// <param name="NewPersons">The Persons it would add.</param>
/// <param name="ChangedPersons">The Persons it would update, with what changes.</param>
/// <param name="NoLongerPresent">The Persons it would flag for a leader because the file no longer lists them.</param>
/// <param name="UnusableRows">Rows with no person ID, or with one another row also carries, or with no name. Confirming is refused while there are any.</param>
/// <param name="UnplacedStatusValues">Membership status texts of the file that land on no status. The Admin chooses one for each; confirming is refused until then.</param>
public sealed record ImportPreview(
    string? Problem,
    IReadOnlyList<ImportNewPerson> NewPersons,
    IReadOnlyList<ImportChangedPerson> ChangedPersons,
    IReadOnlyList<ImportMissingPerson> NoLongerPresent,
    IReadOnlyList<ImportUnusableRow> UnusableRows,
    IReadOnlyList<string> UnplacedStatusValues)
{
    /// <summary>Whether the file would change nothing at all: the directory is already up to date.</summary>
    public bool ChangesNothing => NewPersons.Count == 0 && ChangedPersons.Count == 0 && NoLongerPresent.Count == 0;

    /// <summary>Whether the Import may be confirmed: no problem, no unusable row, and every status text placed.</summary>
    public bool CanConfirm => Problem is null && UnusableRows.Count == 0 && UnplacedStatusValues.Count == 0;
}
