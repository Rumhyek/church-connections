namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets one Rule as an editable draft, or the starting draft for a new Rule. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetRuleService</c>.</remarks>
public interface IGetRuleService
{
    /// <summary>Gets a saved Rule in use.</summary>
    /// <param name="ruleId">The Rule.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The draft, or <see langword="null"/> when there is no such Rule in this church or it is retired.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<RuleDraft?> GetAsync(int ruleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the starting draft for a new Rule: Unit Person, the first Team, the Membership statuses for members and
    /// regular attenders, the first Kind, the first Reason, Continuity "anyone", Interval every month, and no name.
    /// </summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The draft, with no identifier.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<RuleDraft> GetNewAsync(CancellationToken cancellationToken = default);
}
