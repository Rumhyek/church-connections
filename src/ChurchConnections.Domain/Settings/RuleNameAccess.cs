using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Decides whether a preview may name the Persons a Rule's Circumstances single out. Naming them says they have those
/// Circumstances, so it passes through the same field privacy as everywhere else (ADR 0006): the Circumstance field must
/// be visible to the caller, and a Sensitive Circumstance type only to one who may see Sensitive items in full.
/// </summary>
/// <remarks>An Admin on screen sees every field, so for the Admin-only Settings pages this is always true; it is here so the names never depend on that.</remarks>
public static class RuleNameAccess
{
    /// <summary>Says whether the Persons a Rule selects through the given Circumstance types may be named to the caller.</summary>
    /// <param name="fieldAccess">Gives the caller's access on screen.</param>
    /// <param name="circumstanceTypeIds">The Circumstance types the Rule selects on. None means it selects on Membership status alone, which names nothing private.</param>
    /// <param name="lookups">The Circumstance types' Sensitive marks.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns><see langword="true"/> when the names may be shown.</returns>
    public static async Task<bool> MayNameAsync(
        IGetFieldAccessProcessor fieldAccess, IReadOnlyList<int> circumstanceTypeIds, RuleLookups lookups, CancellationToken cancellationToken)
    {
        if (circumstanceTypeIds.Count == 0)
        {
            return true;
        }

        var access = (await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken)).ForRoleAlone();
        var anySensitive = lookups.CircumstanceTypes.Any(t => circumstanceTypeIds.Contains(t.Id) && t.IsSensitive);
        return access.CanSee(BuiltInField.Circumstance) && (!anySensitive || access.SensitiveInFull);
    }
}
