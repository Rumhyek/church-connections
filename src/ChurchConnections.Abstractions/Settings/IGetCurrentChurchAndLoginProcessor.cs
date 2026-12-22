namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// Says which church and which Login the application is working for. The one interface of this kind that the host
/// implements, from the authenticated session; tests supply their own. Domain reads it for the church filter, for audit
/// entries and for every authorization question.
/// </summary>
/// <remarks>
/// Declared here, and not in Domain, because the host implements it. It keeps the "Processor" name it was given when it
/// was Domain's own. Synchronous because the context reads it while a query is built, where nothing can be awaited. It
/// must work for server-rendered pages and inside an Interactive Server circuit, and a WebAssembly client could later
/// be served by an endpoint that implements it from the request. See <see cref="ChurchAndLogin"/>.
/// </remarks>
public interface IGetCurrentChurchAndLoginProcessor
{
    /// <summary>Gets the church and the Login for the current request.</summary>
    /// <returns>The church and Login, with <see langword="null"/> for either that is not known.</returns>
    ChurchAndLogin Get();
}
