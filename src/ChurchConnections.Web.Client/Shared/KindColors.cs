using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Web.Client.Shared;

/// <summary>The one place a Kind's color is turned into the theme's color token, so a badge, a tile and a key always agree.</summary>
public static class KindColors
{
    /// <summary>Gets the name of the theme color a Kind's color stands for.</summary>
    /// <param name="color">The Kind's color.</param>
    /// <returns>The custom property to use as <c>var(token)</c>, such as "--color-kind-call".</returns>
    public static string Token(KindColor color) => color switch
    {
        KindColor.Blue => "--color-kind-call",
        KindColor.Rust => "--color-kind-card",
        KindColor.Olive => "--color-kind-message",
        _ => "--color-kind-visit",
    };
}
