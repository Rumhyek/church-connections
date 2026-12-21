namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// Carries the steps a page adds to the trail, such as a Team's name, from the page to the layout that draws the trail.
/// One instance lives for one request, or one circuit.
/// </summary>
/// <remarks>
/// A page sets the steps with the <see cref="PageTrail"/> component. The shell does no data access; it only draws what
/// it is given.
/// </remarks>
public sealed class PageTrailState
{
    private IReadOnlyList<TrailStep> steps = [];

    /// <summary>Raised when <see cref="Steps"/> changes, so the trail is drawn again.</summary>
    public event Action? Changed;

    /// <summary>The steps the current page adds to the trail. Empty when it adds none.</summary>
    public IReadOnlyList<TrailStep> Steps => steps;

    /// <summary>Replaces the steps the current page adds.</summary>
    /// <param name="newSteps">The steps, in order. An empty list removes them.</param>
    public void Set(IReadOnlyList<TrailStep> newSteps)
    {
        if (steps.SequenceEqual(newSteps))
        {
            return;
        }

        steps = newSteps;
        Changed?.Invoke();
    }
}
