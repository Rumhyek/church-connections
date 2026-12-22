namespace ChurchConnections.Web.Client.Settings;

/// <summary>
/// What the frame tells the section it is drawing, and what a section tells the frame. Cascaded by
/// <c>SettingsFrame</c>; a new instance is made whenever the address changes, so a section that reads it is drawn again.
/// </summary>
public sealed class SettingsFrameContext
{
    private readonly Func<string, bool, Task> reportChange;
    private bool focusRequested;

    /// <summary>Creates the context. Only the frame does.</summary>
    /// <param name="ruleKey">The <c>rule</c> value of the address.</param>
    /// <param name="focusHeading">Whether the section's heading should take focus when it is drawn.</param>
    /// <param name="reportChange">Shows the confirmation and refreshes the section list's summary lines.</param>
    public SettingsFrameContext(string? ruleKey, bool focusHeading, Func<string, bool, Task> reportChange)
    {
        RuleKey = ruleKey;
        focusRequested = focusHeading;
        this.reportChange = reportChange;
    }

    /// <summary>The <c>rule</c> value of the address: a Rule's identifier, <c>new</c>, or <see langword="null"/>. Only the Rules section reads it.</summary>
    public string? RuleKey { get; }

    /// <summary>
    /// Tells the frame a change was kept: it shows the confirmation at the top of the section, with a Close button, and
    /// asks again for every summary line, since a change may alter one (a saved Rule changes "2 Uncovered").
    /// </summary>
    /// <param name="confirmation">One short sentence, for example "Saved “Monthly home bound visit”."</param>
    /// <param name="carryToNextPage">
    /// <see langword="true"/> when the section goes to another address next, which loads the page afresh: the confirmation
    /// is then kept in the browser's session storage and shown once at the top of the page that opens, if it is the same section.
    /// </param>
    /// <returns>A task that completes when the frame has been told.</returns>
    public Task ReportChangeAsync(string confirmation, bool carryToNextPage = false) => reportChange(confirmation, carryToNextPage);

    /// <summary>Asks for the next <see cref="SettingsHeading"/> drawn to take focus, so a keyboard or screen reader user knows the page changed.</summary>
    public void RequestHeadingFocus() => focusRequested = true;

    /// <summary>Answers whether the heading should take focus, and clears the request so only one heading does.</summary>
    /// <returns><see langword="true"/> when focus was requested.</returns>
    public bool TakeHeadingFocusRequest()
    {
        var requested = focusRequested;
        focusRequested = false;
        return requested;
    }
}
