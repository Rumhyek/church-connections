namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// The widths at which the layout changes, in CSS pixels. They are the prototype's values.
/// </summary>
/// <remarks>
/// A CSS media query cannot read a constant, so the stylesheets repeat these numbers. This class is the one place
/// that states them, and a test fails when a stylesheet uses a width that is not listed here.
/// </remarks>
public static class Breakpoints
{
    /// <summary>The widest width that still gets the phone layout: a bottom bar of verbs, a top strip and sheets for panels.</summary>
    public const int PhoneMaxWidth = 699;

    /// <summary>The widest width that still gets the middle layout, where the verb captions are dropped.</summary>
    public const int MiddleMaxWidth = 999;

    /// <summary>
    /// The narrowest width at which Log opens as a dialog over the page. The Log a Connection issue uses it; the
    /// shell does not.
    /// </summary>
    public const int LogDialogMinWidth = 900;

    /// <summary>
    /// The narrowest width at which Settings shows its section list and the chosen section side by side. Below it the list
    /// is the first screen and a section opens over it. Used by <c>SettingsFrame</c>.
    /// </summary>
    public const int SettingsTwoColumnMinWidth = 900;

    /// <summary>
    /// The narrowest width at which the Timelines page puts its key card beside the table. Below it the card sits under the
    /// table, so the table keeps the full width. Used by <c>TimelinesView</c> and <c>TimelineKey</c>.
    /// </summary>
    public const int TimelinesCardBesideMinWidth = 1200;

    /// <summary>
    /// The narrowest width at which Insights shows the "How to read this" card beside the charts and the charts two across.
    /// Below it everything is one column with the card last. Used by <c>InsightsView</c>.
    /// </summary>
    public const int InsightsCardBesideMinWidth = 1100;
}
