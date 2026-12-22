namespace ChurchConnections.Abstractions.Settings;

/// <summary>Brings a retired Rule back as it was. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>RestoreRuleService</c>. Clears <c>IsDeleted</c>; the change is audited.</remarks>
public interface IRestoreRuleService
{
    /// <summary>Brings a retired Rule back.</summary>
    /// <param name="ruleId">The Rule.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns><see langword="true"/> when it was brought back; <see langword="false"/> when there is no such retired Rule.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<bool> RestoreAsync(int ruleId, CancellationToken cancellationToken = default);
}
