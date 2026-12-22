namespace ChurchConnections.Web.Client.Timelines;

/// <summary>The orders the Timelines page can put its rows in.</summary>
public enum TimelineOrder
{
    /// <summary>The Person whose last completed Connection is oldest first, and a Person with none before everyone.</summary>
    QuietestFirst,

    /// <summary>By last name, then first name.</summary>
    AToZ,

    /// <summary>The Person whose last completed Connection is newest first.</summary>
    MostRecentFirst,
}
