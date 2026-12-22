using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Web.Client.Settings;

/// <summary>The words of the Logins and Roles section that depend on what a Service answered, kept apart from the markup.</summary>
public static class LoginsAndRolesWords
{
    /// <summary>The label of a permission on the form that adds a Role.</summary>
    /// <param name="permission">The permission.</param>
    /// <returns>For example "See Care lists".</returns>
    public static string PermissionLabel(Permission permission) => permission switch
    {
        Permission.SeeCareLists => "See Care lists",
        Permission.SeeTimelines => "See Timelines",
        Permission.SeeInsights => "See Insights",
        Permission.ChangeSettings => "Change Settings",
        _ => permission.ToString(),
    };

    /// <summary>What to call a Login in a sentence or a button name: the Person, else the email.</summary>
    /// <param name="login">The Login.</param>
    /// <returns>The name.</returns>
    public static string NameOf(LoginRow login) => login.PersonName ?? login.Email;

    /// <summary>What the Name column shows for a Login.</summary>
    /// <param name="login">The Login.</param>
    /// <returns>The Person's name, "Invitation sent" while nobody has used the Login, otherwise "No linked Person".</returns>
    public static string NameColumn(LoginRow login) =>
        login.PersonName ?? (login.IsInvitation ? "Invitation sent" : "No linked Person");

    /// <summary>The text under "Last signed in".</summary>
    /// <param name="login">The Login.</param>
    /// <returns>A date such as "14 Dec 2026", or "Not yet".</returns>
    public static string LastSignedIn(LoginRow login) =>
        login.LastSignedInOn is { } on ? on.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : "Not yet";

    /// <summary>The refusal shown under the invitation form.</summary>
    /// <param name="outcome">How the invitation ended, other than <see cref="InviteLoginOutcome.Invited"/>.</param>
    /// <param name="email">What was typed.</param>
    /// <returns>The sentence.</returns>
    public static string InviteRefusal(InviteLoginOutcome outcome, string email) => outcome switch
    {
        InviteLoginOutcome.EmailNotValid => "Type the whole email address, for example name@example.org.",
        InviteLoginOutcome.EmailAlreadyHasLogin => $"{email.Trim()} already has a Login.",
        _ => "That Role is no longer there. Choose another.",
    };

    /// <summary>The refusal shown under the form that adds a Role.</summary>
    /// <param name="outcome">How adding ended, other than <see cref="AddRoleOutcome.Added"/>.</param>
    /// <param name="name">What was typed.</param>
    /// <returns>The sentence.</returns>
    public static string AddRoleRefusal(AddRoleOutcome outcome, string name) => outcome switch
    {
        AddRoleOutcome.NameEmpty => "Type a name for the new Role.",
        AddRoleOutcome.NameInUse => $"There is already a Role called \u201c{name.Trim()}\u201d.",
        AddRoleOutcome.NoPermissions => "Tick at least one thing the Role can do.",
        _ => "Change Settings belongs to the Admin and cannot be given to another Role.",
    };
}
