namespace ChurchConnections.Abstractions.Import;

/// <summary>What a column of the Source system's export goes into. Never stored: it is one half of <see cref="ImportTarget"/>, which the Import saves as the mapping rows.</summary>
public enum ImportTargetKind
{
    /// <summary>One of the standard fields, named by <see cref="ImportTarget.StandardField"/>.</summary>
    StandardField = 1,

    /// <summary>A Custom field the church already has, named by <see cref="ImportTarget.CustomFieldId"/>.</summary>
    CustomField = 2,

    /// <summary>A Custom field that does not exist yet. It is created, named after the column, when the Import is confirmed and not before.</summary>
    NewCustomField = 3,

    /// <summary>The column is left out: nothing in it is brought in.</summary>
    DoNotBringIn = 4,
}
