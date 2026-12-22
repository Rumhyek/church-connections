using ChurchConnections.Abstractions.MyVisits;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.MyVisits;

/// <summary>My visits over the invented dataset, where one Elder holds about fifty Households and some have no Caregiver yet.</summary>
public class MyVisitsInventedChurchTests : MyVisitsTest
{
    /// <inheritdoc />
    protected override DatabaseTemplate Template => DatabaseTemplate.InventedChurch;

    [Fact]
    public async Task The_Elders_page_reads_for_an_Admin_with_each_list_ranked_and_the_counts_matching_the_rows()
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
        var visits = await Visits(church, loginId).GetRequiredService<IGetMyVisitsService>().GetAsync(teamId);

        var biggest = visits.Others.MaxBy(o => o.Rows.Count)!;
        Assert.InRange(biggest.Rows.Count, 45, 120);
        Assert.NotNull(visits.NoCaregiver);
        foreach (var list in visits.Others.Append(visits.NoCaregiver))
        {
            Assert.Equal(list.Counts.Needs + list.Counts.Overdue + list.Counts.DueSoon + list.Counts.Current, list.Rows.Count);
            var ranks = list.Rows.Select(r => r.IsNeed ? 0 : r.State!.Value is Abstractions.CareList.CareState.Overdue ? 1 : r.State.Value is Abstractions.CareList.CareState.DueSoon ? 2 : 3).ToList();
            Assert.Equal(ranks.Order().ToList(), ranks);
        }
    }
}
