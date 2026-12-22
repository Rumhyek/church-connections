using ChurchConnections.Abstractions.Settings;
using Microsoft.AspNetCore.Components.Authorization;

namespace ChurchConnections.Web.Access;

/// <summary>
/// Supplies the church and Login of the current call from the signed-in session. It works in both places a Service is
/// called from: a server-rendered request, and inside an Interactive Server circuit, where there is no request to read
/// and the circuit's own authentication state is the truth.
/// </summary>
/// <remarks>
/// Domain reads this through <see cref="IGetCurrentChurchAndLoginProcessor"/> for the church filter, audit entries and
/// every authorization question. To serve a WebAssembly client later, an endpoint in this project reads the same cookie
/// and calls the same Services; nothing in Domain changes. See <see cref="SessionClaims"/>.
/// </remarks>
/// <param name="authentication">The authentication state of the circuit or of the request being rendered.</param>
/// <param name="httpContext">The request, for the moments before a page renders (an authorization check) and for plain endpoints.</param>
public sealed class ClaimsChurchAndLoginProcessor(
    AuthenticationStateProvider authentication,
    IHttpContextAccessor httpContext) : IGetCurrentChurchAndLoginProcessor
{
    /// <inheritdoc />
    public ChurchAndLogin Get()
    {
        // The authentication state is set when a request starts to render and for the life of a circuit. Before that it
        // throws, and the request itself holds the user.
        try
        {
            var state = authentication.GetAuthenticationStateAsync();
            if (state.IsCompletedSuccessfully && SessionClaims.Read(state.Result.User) is { LoginId: not null } known)
            {
                return known;
            }
        }
        catch (InvalidOperationException)
        {
        }

        return SessionClaims.Read(httpContext.HttpContext?.User);
    }
}
