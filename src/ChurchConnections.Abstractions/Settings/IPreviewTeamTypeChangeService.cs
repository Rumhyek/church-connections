namespace ChurchConnections.Abstractions.Settings;

/// <summary>What changing a Team's type would do to its Standing assignments, which the form says before Save.</summary>
public enum TeamTypeChangeEffect
{
    /// <summary>Nothing needs saying: the type is not changing, or no Standing assignment is touched.</summary>
    None = 0,

    /// <summary>Standing to Committee: the Team's Standing assignments are kept but no longer used.</summary>
    SetsAsideStanding = 1,

    /// <summary>Committee to Standing for a Team that has never had Standing assignments: every Household starts with no Caregiver yet.</summary>
    StartsWithNoCaregiver = 2,

    /// <summary>Committee to Standing for a Team that has earlier Standing assignments: they are restored.</summary>
    RestoresStanding = 3,
}

/// <summary>What the Team form says when the Admin picks another Team type.</summary>
/// <param name="Effect">Which of the cases applies.</param>
/// <param name="StandingAssignmentCount">The number of Standing assignments the message names: kept, or restored. Zero when none is named.</param>
/// <param name="Message">The sentence the form shows as a warning, or <see langword="null"/> when <paramref name="Effect"/> is <see cref="TeamTypeChangeEffect.None"/>.</param>
public sealed record TeamTypeChangePreview(TeamTypeChangeEffect Effect, int StandingAssignmentCount, string? Message);

/// <summary>Says what changing a Team's type would touch, without changing anything. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>PreviewTeamTypeChangeService</c>. The change itself is made by <see cref="ISaveTeamService"/>.</remarks>
public interface IPreviewTeamTypeChangeService
{
    /// <summary>Previews changing a Team to a type.</summary>
    /// <param name="teamId">The Team.</param>
    /// <param name="proposedType">The type the Admin picked.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The effect and the sentence for the form. Nothing is changed, and a Team that is not there previews as <see cref="TeamTypeChangeEffect.None"/>.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<TeamTypeChangePreview> PreviewAsync(int teamId, TeamType proposedType, CancellationToken cancellationToken = default);
}
