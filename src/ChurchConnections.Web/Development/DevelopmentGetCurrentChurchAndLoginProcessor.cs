using ChurchConnections.Domain.Data;

namespace ChurchConnections.Web.Development;

/// <summary>
/// A fixed stand-in for sign-in that works for the first church in the database and its first Login, which is where
/// <c>load-invented-church</c> puts the invented church and its Admin. Nothing is real about either.
/// </summary>
/// <remarks>
/// The sign-in issue replaces this implementation of <see cref="IGetCurrentChurchAndLoginProcessor"/> with one that
/// reads the signed-in Login. See also <see cref="DevelopmentGetCurrentUserService"/>, which does the same for the shell.
/// </remarks>
public sealed class DevelopmentGetCurrentChurchAndLoginProcessor : IGetCurrentChurchAndLoginProcessor
{
    /// <summary>The church a database created from scratch gives its first church.</summary>
    public const int DevelopmentChurchId = 1;

    /// <summary>The Login a database created from scratch gives the Admin of its first church.</summary>
    public const int DevelopmentLoginId = 1;

    /// <inheritdoc />
    public ChurchAndLogin Get() => new(DevelopmentChurchId, DevelopmentLoginId);
}
