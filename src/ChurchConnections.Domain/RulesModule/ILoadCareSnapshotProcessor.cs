using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>A church's <see cref="CareSnapshot"/> together with the Fine tuning values to hand to the rules module with it.</summary>
/// <param name="Snapshot">The church's data.</param>
/// <param name="FineTuning">The church's Fine tuning values.</param>
public sealed record LoadedCare(CareSnapshot Snapshot, FineTuningValues FineTuning);

/// <summary>
/// Loads the current church's data into the form the rules module takes. Every Service that needs a state calls this
/// and then the module, so no page writes its own query for states. At the expected size (hundreds of Persons, a few
/// Rules) loading everything is acceptable; caching goes in front of the module later (ADR 0008).
/// </summary>
/// <remarks>Implemented by <see cref="LoadCareSnapshotProcessor"/>. The module itself is in <see cref="RuleCoverage"/>, <see cref="RuleStates"/> and the classes beside it.</remarks>
public interface ILoadCareSnapshotProcessor
{
    /// <summary>Loads the current church's Rules, Persons, Circumstances, Teams, Connections, Needs, assignments and Preferences, without anything deleted, and its Fine tuning values.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The snapshot and the Fine tuning values.</returns>
    Task<LoadedCare> LoadAsync(CancellationToken cancellationToken = default);
}
