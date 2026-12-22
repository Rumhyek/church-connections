using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;
using ChurchConnections.Tests.Access;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>
/// The base for tests of the Rules section's Services. They ask the real Services over a real database, as the Admin or
/// as someone else, and read what comes back. Everything is invented.
/// </summary>
public abstract class RulesTest : AccessTest
{
    /// <summary>A small invented church whose Persons cover every case a Rule preview must tell apart.</summary>
    /// <param name="Church">The church, with its default Teams, lists and four default Rules.</param>
    /// <param name="Alma">A Member. The default Rule for Members' Households covers her Household.</param>
    /// <param name="Bram">A Regular attender with no Circumstance. No default Rule covers him: he is Uncovered.</param>
    /// <param name="Cora">A Regular attender who is home bound. Only the home bound Rule covers her.</param>
    /// <param name="Dov">A Child. No default Rule covers him: he is Uncovered.</param>
    /// <param name="Eli">A Member who is home bound. The home bound Rule and his Household's Elder Rule both cover him.</param>
    /// <param name="Fay">A Regular attender in the Fenwick Household, with Gus.</param>
    /// <param name="Gus">A Child in the Fenwick Household. Uncovered until a Household Rule covers Fay's Household.</param>
    /// <param name="Hal">A Person whose Membership status is Inactive. Never reported as Uncovered.</param>
    protected sealed record SmallChurch(TestChurch Church, int Alma, int Bram, int Cora, int Dov, int Eli, int Fay, int Gus, int Hal);

    /// <summary>Makes the small church.</summary>
    protected async Task<SmallChurch> SmallChurchAsync()
    {
        var church = await NewChurchAsync();
        var alma = await church.AddPersonAsync("Alma", "Alderwick");
        var bram = await church.AddPersonAsync("Bram", "Bramford", status: "Regular attender");
        var cora = await church.AddPersonAsync("Cora", "Cobbury", status: "Regular attender");
        var dov = await church.AddPersonAsync("Dov", "Dunstead", status: "Child");
        var eli = await church.AddPersonAsync("Eli", "Elmstead");
        var fenwick = await church.AddHouseholdAsync("Fenwick");
        var fay = await church.AddPersonAsync("Fay", "Fenwick", fenwick, "Regular attender");
        var gus = await church.AddPersonAsync("Gus", "Fenwick", fenwick, "Child");
        var hal = await church.AddPersonAsync("Hal", "Hazelhurst", status: "Inactive");
        await AddCircumstanceAsync(church, cora, "Home bound");
        await AddCircumstanceAsync(church, eli, "Home bound");
        return new SmallChurch(church, alma, bram, cora, dov, eli, fay, gus, hal);
    }

    /// <summary>Gives a Person a Circumstance that began long ago and has not ended.</summary>
    protected async Task AddCircumstanceAsync(TestChurch church, int personId, string typeName)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        context.Circumstances.Add(new Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = new DateOnly(2026, 1, 1) });
        await context.SaveChangesAsync();
    }

    /// <summary>Gets a Service for the church's Admin.</summary>
    protected T AdminService<T>(TestChurch church) where T : notnull => AsAdmin(church).GetRequiredService<T>();

    /// <summary>Gets the saved Rule with this name as the editor's draft.</summary>
    protected async Task<RuleDraft> DraftOfAsync(TestChurch church, string ruleName)
    {
        var id = await church.RuleIdAsync(ruleName);
        return (await AdminService<IGetRuleService>(church).GetAsync(id))!;
    }

    /// <summary>Finds the identifier of a Kind, Reason, status or Circumstance type by name, for building a draft.</summary>
    protected async Task<int[]> IdsAsync(TestChurch church, string list, params string[] names)
    {
        var ids = new List<int>();
        foreach (var name in names)
        {
            ids.Add(list switch
            {
                "status" => await church.MembershipStatusIdAsync(name),
                "circumstance" => await church.CircumstanceTypeIdAsync(name),
                "kind" => await church.KindIdAsync(name),
                "reason" => await church.ReasonIdAsync(name),
                _ => throw new ArgumentException(list),
            });
        }

        return ids.ToArray();
    }

    /// <summary>Makes scopes for a Viewer, a custom Role holding every permission but Change Settings, and a Team's Coordinator who is not an Admin.</summary>
    protected async Task<IReadOnlyList<(string Who, IServiceProvider Scope)>> NotAdminsAsync(TestChurch church)
    {
        var viewer = await AddLoginAsync(church, "viewer.rules@example.org");
        var customRole = await AddCustomRoleAsync(church, "Everything but Settings", Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights);
        var custom = await AddLoginAsync(church, "custom.rules@example.org", roleId: customRole);
        var coordinator = await church.AddPersonAsync("Cory", "Coordinator");
        await church.AddTeamAsync("Coordinated Team", TeamType.Committee, coordinator);
        var coordinating = await AddLoginAsync(church, "coordinator.rules@example.org", personId: coordinator);
        return
        [
            ("Viewer", As(church.Id, viewer)),
            ("custom Role", As(church.Id, custom)),
            ("Team's Coordinator", As(church.Id, coordinating)),
        ];
    }
}
