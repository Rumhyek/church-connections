using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Households;

/// <summary>The Households page over the invented dataset, where one Elder holds about fifty Households and a few have no Caregiver yet.</summary>
public class HouseholdsInventedChurchTests : HouseholdsTest
{
    /// <inheritdoc />
    protected override DatabaseTemplate Template => DatabaseTemplate.InventedChurch;

    [Fact]
    public async Task The_Elders_page_reads_for_an_Admin_with_the_counts_matching_the_listed_Households()
    {
        int churchId, loginId, teamId;
        await using (var unscoped = Context(churchId: null))
        {
            churchId = await unscoped.Churches.OrderBy(c => c.Id).Select(c => c.Id).FirstAsync();
            loginId = await unscoped.Logins.AcrossChurches("test reads the first church's Admin").Where(l => l.ChurchId == churchId && l.Role!.BuiltIn == BuiltInRole.Admin).Select(l => l.Id).FirstAsync();
        }

        await using (var context = Context(churchId))
        {
            teamId = await context.Teams.Where(t => t.Name == "Elders").Select(t => t.Id).SingleAsync();
        }

        var church = new TestChurch(this, churchId, loginId);
        var page = await Households(church, loginId).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(teamId);

        Assert.InRange(page.Caregivers.Max(c => c.HouseholdCount), 40, 120);
        Assert.True(page.NoCaregiverCount >= 2);
        Assert.Equal(page.Households.Count, page.Caregivers.Sum(c => c.HouseholdCount) + page.NoCaregiverCount);
        Assert.Equal(page.NoCaregiverCount, page.Households.Count(h => h.CaregiverId is null));
        Assert.Equal(page.Households.Select(h => h.HouseholdId).Distinct().Count(), page.Households.Count);
    }
}
