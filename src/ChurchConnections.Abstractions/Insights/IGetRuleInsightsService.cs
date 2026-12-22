namespace ChurchConnections.Abstractions.Insights;

/// <summary>
/// Gets everything the Insights page draws for one Rule: the Continuity and Interval groups with their Lift and Arrival
/// trend, the sentences under the charts, and Coverage. Refuses a Login whose Role does not hold See Insights, in Domain
/// and not in the page. Never names, ranks or scores a Caregiver, and never changes a Rule.
/// </summary>
/// <remarks>Implemented in Domain by <c>GetRuleInsightsService</c>. The Rules to choose from come from <see cref="IGetInsightsRulesService"/>.</remarks>
public interface IGetRuleInsightsService
{
    /// <summary>Gets the Insights of a Rule.</summary>
    /// <param name="ruleId">The Rule.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Insights, or <see langword="null"/> when the church has no such Rule in use.</returns>
    /// <exception cref="Settings.NotPermittedException">The Login's Role does not hold See Insights.</exception>
    Task<RuleInsights?> GetAsync(int ruleId, CancellationToken cancellationToken = default);
}
