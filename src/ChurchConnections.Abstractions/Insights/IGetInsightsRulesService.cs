namespace ChurchConnections.Abstractions.Insights;

/// <summary>One Rule in the Insights chooser.</summary>
/// <param name="RuleId">The Rule's identifier.</param>
/// <param name="ShortName">The Rule's short name.</param>
/// <param name="Sentence">The Rule's sentence.</param>
/// <param name="TeamId">The Rule's Team, so two Teams with the same Team name stay apart.</param>
/// <param name="TeamName">The Rule's Team's name, which the chooser groups by.</param>
public sealed record InsightsRuleChoice(int RuleId, string ShortName, string Sentence, int TeamId, string TeamName);

/// <summary>
/// Gets the Rules the Insights chooser offers: the Rules in use, in the church's Team order. Refuses a Login whose Role
/// does not hold See Insights.
/// </summary>
/// <remarks>Implemented in Domain by <c>GetInsightsRulesService</c>.</remarks>
public interface IGetInsightsRulesService
{
    /// <summary>Gets the Rules to choose from.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Rules, Team by Team, and by name within a Team. Empty when the church has no Rule in use.</returns>
    /// <exception cref="Settings.NotPermittedException">The Login's Role does not hold See Insights.</exception>
    Task<IReadOnlyList<InsightsRuleChoice>> GetAsync(CancellationToken cancellationToken = default);
}
