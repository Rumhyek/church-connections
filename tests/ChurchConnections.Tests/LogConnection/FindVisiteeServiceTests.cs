using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.LogConnection;

/// <summary>The Visitee search, through <see cref="IFindVisiteeService"/>.</summary>
public class FindVisiteeServiceTests : LogConnectionTest
{
    private Task<IReadOnlyList<LogVisitee>> FindAsync(LogScene scene, int loginId, string text, int maximum = 8) =>
        As(scene.Church, loginId).GetRequiredService<IFindVisiteeService>().FindAsync(text, maximum);

    [Fact]
    public async Task A_name_matches_on_part_of_the_first_or_last_name_whatever_the_case_and_returns_the_Household()
    {
        var scene = await SceneAsync();

        var byLast = await FindAsync(scene, scene.QuinLogin, "pellw");
        var byFirst = await FindAsync(scene, scene.QuinLogin, "CLEM");

        Assert.Equal([scene.Clement, scene.Dorothy], byLast.Select(p => p.PersonId));
        var clement = Assert.Single(byFirst);
        Assert.Equal(("Clement", "Clement Pellworth", "Pellworth", scene.PellworthHousehold), (clement.FirstName, clement.FullName, clement.HouseholdName, clement.HouseholdId));
    }

    [Fact]
    public async Task Every_word_must_match_so_two_Persons_with_similar_names_are_told_apart()
    {
        var scene = await SceneAsync();
        var otherDorothy = await scene.Church.AddPersonAsync("Dorothy", "Quarry");

        var found = await FindAsync(scene, scene.QuinLogin, "dorothy quarry");

        Assert.Equal([otherDorothy], found.Select(p => p.PersonId));
    }

    [Fact]
    public async Task Nobody_by_that_name_is_an_empty_list_and_so_is_empty_text()
    {
        var scene = await SceneAsync();

        Assert.Empty(await FindAsync(scene, scene.QuinLogin, "zzzz"));
        Assert.Empty(await FindAsync(scene, scene.QuinLogin, "   "));
    }

    [Fact]
    public async Task Wildcard_characters_in_the_text_are_literal()
    {
        var scene = await SceneAsync();

        Assert.Empty(await FindAsync(scene, scene.QuinLogin, "%"));
        Assert.Empty(await FindAsync(scene, scene.QuinLogin, "_"));
    }

    [Fact]
    public async Task No_more_than_the_maximum_come_back_and_a_deleted_Person_is_not_found()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            (await context.Persons.SingleAsync(p => p.Id == scene.Clement)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var one = await FindAsync(scene, scene.QuinLogin, "e", maximum: 1);
        var all = await FindAsync(scene, scene.QuinLogin, "pellworth");

        Assert.Single(one);
        Assert.Equal([scene.Dorothy], all.Select(p => p.PersonId));
    }

    [Fact]
    public async Task A_Viewer_who_is_not_a_Caregiver_is_refused()
    {
        var scene = await SceneAsync();

        await Assert.ThrowsAsync<NotPermittedException>(() => FindAsync(scene, scene.SamLogin, "pell"));
    }
}
