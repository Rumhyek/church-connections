namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// The three things a person comes to the application to do. Every page except Home and Settings belongs to one.
/// </summary>
public enum ShellVerb
{
    /// <summary>The page belongs to none of the verbs: Home, Settings and addresses that do not exist.</summary>
    None,

    /// <summary>Plan: who needs a visit and who is going. Opens a panel holding Care list, Timelines and Insights.</summary>
    Plan,

    /// <summary>Log: record a visit. A plain link to the Log a Connection address.</summary>
    Log,

    /// <summary>Look up: find someone. Opens a panel holding the search and "Browse everyone".</summary>
    LookUp,
}
