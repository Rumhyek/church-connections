namespace ChurchConnections.Abstractions.Settings;

/// <summary>Retires a Rule: it stops putting anyone on a Care list, and its Connections stay on every Timeline. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>RetireRuleService</c>. Retiring sets <c>IsDeleted</c> and is audited.</remarks>
public interface IRetireRuleService
{
    /// <summary>Retires a Rule that is in use.</summary>
    /// <param name="ruleId">The Rule.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns><see langword="true"/> when it was retired; <see langword="false"/> when there is no such Rule in use.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<bool> RetireAsync(int ruleId, CancellationToken cancellationToken = default);
}
