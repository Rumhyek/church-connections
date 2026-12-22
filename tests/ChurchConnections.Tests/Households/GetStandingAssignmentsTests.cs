using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Households;

/// <summary>What the Households page reads for a Standing Team.</summary>
public class GetStandingAssignmentsTests : HouseholdsTest
{
    [Fact]
    public async Task The_page_counts_each_Caregivers_Households_in_Team_order_and_the_Households_with_no_Caregiver_yet()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var households = await AddHouseholdsAsync(scene.Church, 5);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[1]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[2]);

        var page = await ReadAsCoordinatorAsync(scene);

        Assert.Equal("Test Elders", page.TeamName);
        Assert.Equal(scene.Ada, page.CoordinatorId);
        Assert.Equal("Ada Wrenfield", page.CoordinatorName);
        Assert.Equal(
            [("Ada Wrenfield", 1), ("Ben Yarrowby", 0), ("Cara Zellmoor", 2)],
            page.Caregivers.Select(c => (c.Name, c.HouseholdCount)).ToArray());
        Assert.Equal([scene.Ada, scene.Ben, scene.Cara], page.Caregivers.Select(c => c.CaregiverId).ToArray());
        Assert.Equal(2, page.NoCaregiverCount);
    }

    [Fact]
    public async Task Every_covered_Household_is_listed_in_name_order_with_its_Caregiver_address_and_last_counted_Connection()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, quillPeople) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        var (marlowes, _) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo", "Kit");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-30), Abstractions.LogConnection.Outcome.Completed, quillPeople);
        await AddConnectionAsync(scene.Church, scene.Ben, scene.Team, Today.AddDays(-2), Abstractions.LogConnection.Outcome.Attempted, quillPeople);

        var page = await ReadAsCoordinatorAsync(scene);

        var marlowe = page.Households[0];
        var quill = page.Households[1];
        Assert.Equal(["Marlowe", "Quill"], page.Households.Select(h => h.Name).ToArray());
        Assert.Equal((marlowes, "Jo Marlowe", "1 Invented Lane", (int?)null, (string?)null, (DateOnly?)null), (marlowe.HouseholdId, marlowe.FirstPersonName, marlowe.Address, marlowe.CaregiverId, marlowe.CaregiverName, marlowe.LastConnectionDate));
        Assert.Equal((quills, "Pat Quill", scene.Ben, "Ben Yarrowby", (DateOnly?)Today.AddDays(-30)), (quill.HouseholdId, quill.FirstPersonName, quill.CaregiverId, quill.CaregiverName, quill.LastConnectionDate));
        Assert.Equal(quillPeople[0], quill.FirstPersonId);
    }

    [Fact]
    public async Task A_Household_no_Rule_of_the_Team_covers_does_not_appear()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Members only", scene.Team, Unit.Household, 365);
        await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        var (away, _) = await AddHouseholdAsync(scene.Church, "Away", "Jo");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, away);
        await using (var context = scene.Church.Context())
        {
            var moved = await scene.Church.MembershipStatusIdAsync("Moved away");
            foreach (var person in context.Persons.Where(p => p.HouseholdId == away))
            {
                person.MembershipStatusId = moved;
            }

            await context.SaveChangesAsync();
        }

        var page = await ReadAsCoordinatorAsync(scene);

        Assert.Equal(["Quill"], page.Households.Select(h => h.Name).ToArray());
        Assert.Equal(1, page.NoCaregiverCount);
        Assert.Equal(0, page.Caregivers.Single(c => c.CaregiverId == scene.Ben).HouseholdCount);
    }

    [Fact]
    public async Task With_two_Rules_a_Household_has_one_Standing_assignment_and_reads_the_same_Caregiver()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        await AddRuleAsync(scene.Church, "Quarterly visit", scene.Team, Unit.Household, 90);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, quills);

        var page = await ReadAsCoordinatorAsync(scene);

        var quill = Assert.Single(page.Households);
        Assert.Equal(scene.Cara, quill.CaregiverId);
        Assert.Equal(1, page.Caregivers.Single(c => c.CaregiverId == scene.Cara).HouseholdCount);
        Assert.Equal(0, page.NoCaregiverCount);
    }

    [Fact]
    public async Task The_same_Household_can_have_a_different_Caregiver_on_a_second_Standing_Team()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        await AddRuleAsync(scene.Church, "Other yearly visit", scene.OtherTeam, Unit.Household, 365);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);
        var dev = await Households(scene.Church, scene.OtherCoordinatorLogin).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(scene.OtherTeam);

        Assert.Equal(scene.Ben, (await ReadAsCoordinatorAsync(scene)).Households.Single().CaregiverId);
        Assert.Null(dev.Households.Single().CaregiverId);
    }

    [Fact]
    public async Task Another_churchs_Households_and_Caregivers_never_appear()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        var other = await NewChurchAsync();
        var stranger = await other.AddPersonAsync("Sol", "Nowhere", status: "Inactive");
        var otherTeam = await other.AddTeamAsync("Their Elders", TeamType.Standing, stranger);
        await AddRuleAsync(other, "Yearly visit", otherTeam, Unit.Household, 365);
        var (theirs, _) = await AddHouseholdAsync(other, "Theirs", "Kit");
        await AddStandingAsync(other, otherTeam, stranger, theirs);

        var page = await ReadAsCoordinatorAsync(scene);

        Assert.Equal(["Quill"], page.Households.Select(h => h.Name).ToArray());
        Assert.DoesNotContain(page.Caregivers, c => c.CaregiverId == stranger);
    }

    [Fact]
    public async Task Reading_a_Committee_Team_is_refused_as_not_Standing()
    {
        var scene = await SceneAsync();
        var committee = await scene.Church.AddTeamAsync("Committee", TeamType.Committee, scene.Ada);

        await Assert.ThrowsAsync<NotAStandingTeamException>(() =>
            Households(scene.Church, scene.AdaLogin).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(committee));
    }

    [Fact]
    public async Task Reading_a_Team_that_does_not_exist_is_refused_as_not_Standing()
    {
        var scene = await SceneAsync();

        await Assert.ThrowsAsync<NotAStandingTeamException>(() =>
            Households(scene.Church, scene.Church.AdminLoginId).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(99999));
    }
}
