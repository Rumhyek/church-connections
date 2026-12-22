namespace ChurchConnections.Abstractions.Import;

/// <summary>Where one column of the export goes. Make one with the static members, which keep the parts consistent.</summary>
/// <param name="Kind">What sort of target this is.</param>
/// <param name="StandardField">The standard field, when <paramref name="Kind"/> is <see cref="ImportTargetKind.StandardField"/>.</param>
/// <param name="CustomFieldId">The Custom field's identifier, when <paramref name="Kind"/> is <see cref="ImportTargetKind.CustomField"/>.</param>
/// <remarks>The Domain entity <c>ImportColumnMapping</c> is what remembers a target between Imports.</remarks>
public sealed record ImportTarget(ImportTargetKind Kind, StandardImportField? StandardField = null, int? CustomFieldId = null)
{
    /// <summary>The column is not brought in.</summary>
    public static ImportTarget DoNotBringIn { get; } = new(ImportTargetKind.DoNotBringIn);

    /// <summary>The column becomes a new Custom field named after it.</summary>
    public static ImportTarget NewCustomField { get; } = new(ImportTargetKind.NewCustomField);

    /// <summary>The column goes into a standard field.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The target.</returns>
    public static ImportTarget Standard(StandardImportField field) => new(ImportTargetKind.StandardField, field);

    /// <summary>The column goes into an existing Custom field.</summary>
    /// <param name="customFieldId">The Custom field's identifier.</param>
    /// <returns>The target.</returns>
    public static ImportTarget Custom(int customFieldId) => new(ImportTargetKind.CustomField, CustomFieldId: customFieldId);
}
