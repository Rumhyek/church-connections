namespace ChurchConnections.Web.Client.LogConnection;

/// <summary>
/// Tells the page behind the Log dialog that a Connection was saved, changed or removed, so it can read its data again
/// without losing its scroll position, filters or selection.
/// </summary>
/// <remarks>
/// One instance lives for one circuit. A page whose data shows states or Timelines subscribes in
/// <c>OnInitialized</c>, reads again in the handler, calls <c>StateHasChanged</c> through <c>InvokeAsync</c>, and
/// unsubscribes when it is disposed. <see cref="LogForm"/> raises it. A server-rendered page that subscribes to nothing is
/// refreshed by <see cref="LogDialog"/> when the dialog closes after a save. The interactive Care list meeting
/// (<c>CommitteeCareListMeeting</c>) subscribes and calls its <c>RefreshAsync</c>.
/// </remarks>
public sealed class ConnectionLoggedNotifier
{
    /// <summary>Raised after a Connection was saved, changed or removed.</summary>
    public event Action? ConnectionLogged;

    /// <summary>
    /// Whether any component is listening. <see cref="LogDialog"/> refreshes a server-rendered page behind it only when
    /// nothing is, since a page that listens reads its own data again and keeps its place.
    /// </summary>
    public bool HasSubscribers => ConnectionLogged is not null;

    /// <summary>Raises <see cref="ConnectionLogged"/>.</summary>
    public void Notify() => ConnectionLogged?.Invoke();
}
