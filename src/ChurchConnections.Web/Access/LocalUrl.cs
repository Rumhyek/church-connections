namespace ChurchConnections.Web.Access;

/// <summary>Keeps the address a person returns to after signing in inside the application.</summary>
public static class LocalUrl
{
    /// <summary>
    /// Returns the address if it is a path inside this application, and the home page otherwise. An address that names
    /// another site, such as <c>//elsewhere.example</c>, is the open redirect this exists to refuse.
    /// </summary>
    /// <param name="returnUrl">The address asked for, as given.</param>
    /// <returns>A path that starts with a single slash.</returns>
    public static string Safe(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl)
        && returnUrl.StartsWith('/')
        && !returnUrl.StartsWith("//", StringComparison.Ordinal)
        && !returnUrl.StartsWith("/\\", StringComparison.Ordinal)
        && !returnUrl.Contains('\n') && !returnUrl.Contains('\r')
            ? returnUrl
            : "/";
}
