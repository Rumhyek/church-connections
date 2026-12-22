namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Every duration and limit of sign-in, with its default, in one place. The host binds the <c>Access</c> section of its
/// configuration to this class, so a deployment can change any value without a code change.
/// </summary>
public sealed class AccessOptions
{
    /// <summary>The name of the configuration section.</summary>
    public const string SectionName = "Access";

    /// <summary>How many digits a sign-in code has. Fixed: the sign-in page and the email say 6.</summary>
    public const int CodeLength = 6;

    /// <summary>How long a sign-in code works. Decided: 10 minutes.</summary>
    public TimeSpan CodeLifetime { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>How long a device stays signed in. Decided: 90 days, counted from the sign-in and not extended by use.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromDays(90);

    /// <summary>How long after a code is sent before another may be asked for. Not in the docs: a minute.</summary>
    public TimeSpan ResendWait { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How many wrong codes lock sign-in for a Login. Not in the docs: five.</summary>
    public int MaxWrongCodes { get; set; } = 5;

    /// <summary>How long sign-in stays locked after too many wrong codes. Not in the docs: 15 minutes.</summary>
    public TimeSpan LockoutLength { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// How often an existing session, in a cookie or an open circuit, is checked against the Login. Removing a Login
    /// ends its sessions within this time. Not in the docs: a minute.
    /// </summary>
    public TimeSpan SessionValidationInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The name the emails use for the application.</summary>
    public string ApplicationName { get; set; } = "Church Connections";

    /// <summary>The address people sign in at, for the invitation to say. Optional: without it the invitation says only to open the application.</summary>
    public string? SignInAddress { get; set; }

    /// <summary>The email of the first Admin, created by the <c>create-first-admin</c> step when the church has no Login. Optional.</summary>
    public string? FirstAdminEmail { get; set; }

    /// <summary>The name given to the first church if the <c>create-first-admin</c> step has to create it.</summary>
    public string FirstChurchName { get; set; } = "My Church";
}
