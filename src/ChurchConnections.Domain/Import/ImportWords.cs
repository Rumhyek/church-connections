using ChurchConnections.Abstractions.Import;

namespace ChurchConnections.Domain.Import;

/// <summary>The words the Import uses for its standard fields and for what a changed Person changed. They are composed here and nowhere else.</summary>
internal static class ImportWords
{
    public const string FirstName = "First name";
    public const string LastName = "Last name";
    public const string Phone = "Phone";
    public const string Email = "Email";
    public const string BirthDate = "Birth date";
    public const string Household = "Household";
    public const string HouseholdName = "Household name";
    public const string Address = "Address";
    public const string MembershipStatus = "Membership status";

    /// <summary>What a standard field is called beside the column that goes into it.</summary>
    public static string For(StandardImportField field) => field switch
    {
        StandardImportField.SourcePersonId => "Source system person ID",
        StandardImportField.FirstName => FirstName,
        StandardImportField.LastName => LastName,
        StandardImportField.Phone => Phone,
        StandardImportField.Email => Email,
        StandardImportField.BirthDate => BirthDate,
        StandardImportField.HouseholdKey => "Source system household ID",
        StandardImportField.HouseholdName => HouseholdName,
        StandardImportField.Address => Address,
        StandardImportField.MembershipStatus => MembershipStatus,
        _ => field.ToString(),
    };
}
