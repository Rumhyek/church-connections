using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Answers "may the current Login do this?" (ADR 0010). Every Service implementation asks it before doing anything,
/// through the <c>Require...</c> extension methods in <see cref="AuthorizeActionExtensions"/>, so a refusal fails one way:
/// <see cref="NotPermittedException"/>. The answers come from the Login's Role, the Teams its linked Person
/// coordinates, and whether that Person is the Caregiver on the Connection; they are read at each call, so a change in
/// Settings applies at the next call.
/// </summary>
/// <remarks>
/// Each question is named for what a page issue's Service does, so every Service asks it the same way. No current Login
/// answers <see langword="false"/> to all of them. An Admin means the built-in Admin Role only. Implemented by
/// <see cref="AuthorizeActionProcessor"/>.
/// </remarks>
public interface IAuthorizeActionProcessor
{
    /// <summary>Read Care lists, Timelines or Insights: the Login's Role holds the permission.</summary>
    /// <param name="permission">The permission, one of See Care lists, See Timelines or See Insights.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>Whether the Login may.</returns>
    Task<bool> MayAsync(Permission permission, CancellationToken cancellationToken = default);

    /// <summary>
    /// Change Settings (Teams and their Coordinators, Rules, lists, privacy, Logins and Roles, Fine tuning), or upload or
    /// apply an Import, or see its reminders and flags, or set a Person's Membership status: the Admin Role alone.
    /// </summary>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>Whether the Login may.</returns>
    Task<bool> MayChangeSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Make or change an Assignment on a Team, set or change a Standing assignment, raise a Need, or close one of the
    /// Team's Needs by hand: the Team's Coordinator, or an Admin. Coordinating another Team, or being a Caregiver on this
    /// one, is not enough.
    /// </summary>
    /// <param name="teamId">The Team.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>Whether the Login may.</returns>
    Task<bool> MayActForTeamAsync(int teamId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Log a Connection. A Login linked to a Caregiver may log its own, whatever its Role. A Coordinator may log on a
    /// Caregiver's behalf when the Caregiver is on the Team and the Connection is made for it. An Admin may log any.
    /// </summary>
    /// <param name="caregiverId">The Person who made the visit.</param>
    /// <param name="teamId">The Team the Connection is made for.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>Whether the Login may.</returns>
    Task<bool> MayLogConnectionAsync(int caregiverId, int teamId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Correct or remove a Connection: its Caregiver, if the Login is linked to them; the Coordinator of the Team the
    /// Connection was made for; an Admin. Which Teams the Caregiver happens to be on plays no part.
    /// </summary>
    /// <param name="caregiverId">The Connection's Caregiver.</param>
    /// <param name="teamId">The Team the Connection was made for.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>Whether the Login may.</returns>
    Task<bool> MayCorrectConnectionAsync(int caregiverId, int teamId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Add, change or end a Person's Circumstance, or set their Preference: the Coordinator of any Team, or an Admin.
    /// These belong to a Person and not to a Team.
    /// </summary>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>Whether the Login may.</returns>
    Task<bool> MayChangeCircumstanceOrPreferenceAsync(CancellationToken cancellationToken = default);
}

/// <summary>The <c>Require...</c> form of each question in <see cref="IAuthorizeActionProcessor"/>: the question, then a refusal.</summary>
public static class AuthorizeActionExtensions
{
    /// <summary>Refuses unless the Login's Role holds the permission.</summary>
    /// <param name="authorize">The processor.</param>
    /// <param name="permission">The permission.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>A task that completes if allowed.</returns>
    /// <exception cref="NotPermittedException">Not allowed.</exception>
    public static async Task RequireAsync(this IAuthorizeActionProcessor authorize, Permission permission, CancellationToken cancellationToken = default) =>
        Require(await authorize.MayAsync(permission, cancellationToken), $"The Role does not hold {permission}.");

    /// <summary>Refuses unless the Login is an Admin.</summary>
    /// <param name="authorize">The processor.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>A task that completes if allowed.</returns>
    /// <exception cref="NotPermittedException">Not allowed.</exception>
    public static async Task RequireChangeSettingsAsync(this IAuthorizeActionProcessor authorize, CancellationToken cancellationToken = default) =>
        Require(await authorize.MayChangeSettingsAsync(cancellationToken), "Only an Admin may do this.");

    /// <summary>Refuses unless the Login may act for the Team.</summary>
    /// <param name="authorize">The processor.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>A task that completes if allowed.</returns>
    /// <exception cref="NotPermittedException">Not allowed.</exception>
    public static async Task RequireActForTeamAsync(this IAuthorizeActionProcessor authorize, int teamId, CancellationToken cancellationToken = default) =>
        Require(await authorize.MayActForTeamAsync(teamId, cancellationToken), "Only the Team's Coordinator or an Admin may do this.");

    /// <summary>Refuses unless the Login may log the Connection.</summary>
    /// <param name="authorize">The processor.</param>
    /// <param name="caregiverId">The Caregiver.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>A task that completes if allowed.</returns>
    /// <exception cref="NotPermittedException">Not allowed.</exception>
    public static async Task RequireLogConnectionAsync(this IAuthorizeActionProcessor authorize, int caregiverId, int teamId, CancellationToken cancellationToken = default) =>
        Require(await authorize.MayLogConnectionAsync(caregiverId, teamId, cancellationToken), "This Connection may not be logged by you.");

    /// <summary>Refuses unless the Login may correct or remove the Connection.</summary>
    /// <param name="authorize">The processor.</param>
    /// <param name="caregiverId">The Caregiver.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>A task that completes if allowed.</returns>
    /// <exception cref="NotPermittedException">Not allowed.</exception>
    public static async Task RequireCorrectConnectionAsync(this IAuthorizeActionProcessor authorize, int caregiverId, int teamId, CancellationToken cancellationToken = default) =>
        Require(await authorize.MayCorrectConnectionAsync(caregiverId, teamId, cancellationToken), "This Connection may not be changed by you.");

    /// <summary>Refuses unless the Login may change Circumstances and Preference.</summary>
    /// <param name="authorize">The processor.</param>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>A task that completes if allowed.</returns>
    /// <exception cref="NotPermittedException">Not allowed.</exception>
    public static async Task RequireChangeCircumstanceOrPreferenceAsync(this IAuthorizeActionProcessor authorize, CancellationToken cancellationToken = default) =>
        Require(await authorize.MayChangeCircumstanceOrPreferenceAsync(cancellationToken), "Only a Team's Coordinator or an Admin may do this.");

    private static void Require(bool allowed, string refusal)
    {
        if (!allowed)
        {
            throw new NotPermittedException(refusal);
        }
    }
}
