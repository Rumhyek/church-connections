using ChurchConnections.Abstractions.Import;

namespace ChurchConnections.Domain.Import;

/// <summary>
/// The starting mapping: what a column goes into the first time the app sees its name, so the first Import does not map every
/// column from nothing. It is names only, matched without regard to case, spaces or punctuation.
/// </summary>
/// <remarks>
/// <b>These names are placeholders.</b> The real column names of the ShelbyNext Membership export, and which one is the
/// person ID, come from a real export the owner reads outside this repository (see issue #19). Once known they replace the
/// names below. A further Source system needs no code: its columns are mapped by the Admin and then remembered
/// (<see cref="ImportColumnMapping"/>).
/// </remarks>
internal static class StarterImportMapping
{
    private static readonly Dictionary<string, StandardImportField> Known = new()
    {
        ["personid"] = StandardImportField.SourcePersonId,
        ["sourcepersonid"] = StandardImportField.SourcePersonId,
        ["individualid"] = StandardImportField.SourcePersonId,
        ["memberid"] = StandardImportField.SourcePersonId,
        ["firstname"] = StandardImportField.FirstName,
        ["givenname"] = StandardImportField.FirstName,
        ["lastname"] = StandardImportField.LastName,
        ["surname"] = StandardImportField.LastName,
        ["phone"] = StandardImportField.Phone,
        ["phonenumber"] = StandardImportField.Phone,
        ["mobile"] = StandardImportField.Phone,
        ["email"] = StandardImportField.Email,
        ["emailaddress"] = StandardImportField.Email,
        ["birthdate"] = StandardImportField.BirthDate,
        ["dateofbirth"] = StandardImportField.BirthDate,
        ["birthday"] = StandardImportField.BirthDate,
        ["dob"] = StandardImportField.BirthDate,
        ["householdid"] = StandardImportField.HouseholdKey,
        ["familyid"] = StandardImportField.HouseholdKey,
        ["householdkey"] = StandardImportField.HouseholdKey,
        ["household"] = StandardImportField.HouseholdName,
        ["householdname"] = StandardImportField.HouseholdName,
        ["address"] = StandardImportField.Address,
        ["homeaddress"] = StandardImportField.Address,
        ["membershipstatus"] = StandardImportField.MembershipStatus,
        ["status"] = StandardImportField.MembershipStatus,
    };

    /// <summary>Guesses the standard field for a column name.</summary>
    /// <param name="columnName">The column's name as the file spells it.</param>
    /// <returns>The field, or <see langword="null"/> when the starting mapping does not know the name.</returns>
    public static StandardImportField? Guess(string columnName)
    {
        var plain = new string(columnName.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        return Known.TryGetValue(plain, out var field) ? field : null;
    }
}
