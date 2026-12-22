namespace ChurchConnections.Web.Client.Settings;

/// <summary>The sort of message a <see cref="SettingsCallout"/> is.</summary>
public enum SettingsCalloutKind
{
    /// <summary>Something the Admin should think about before going on, with a warning mark.</summary>
    Warning,

    /// <summary>Good news, such as a gap that a change would close, with a check mark.</summary>
    Good,

    /// <summary>A plain list of what is missing, with no mark.</summary>
    Hint,
}
