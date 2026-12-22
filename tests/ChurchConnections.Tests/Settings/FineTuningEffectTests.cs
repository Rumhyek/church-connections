using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Home;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Home;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>A saved Fine tuning value reaches the Services that read it, with nothing in between.</summary>
public class FineTuningEffectTests : FineTuningTest
{
    private readonly List<ServiceProvider> readers = [];

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var reader in readers)
        {
            await reader.DisposeAsync();
        }

        await base.DisposeAsync();
    }

    [Fact]
    public async Task Widening_Due_soon_turns_a_Current_row_into_Due_soon_on_the_Care_list_chooser()
    {
        var small = await SmallChurchAsync();
        await BackdateRulesAsync(small.Church);
        var weCare = await small.Church.TeamIdAsync("We Care Committee");
        await small.Church.AddConnectionAsync(small.Cora, weCare, Today.AddDays(-17), small.Cora);
        var chooser = Reader(small.Church).GetRequiredService<IGetCareListTeamsService>();
        Assert.Equal(0, Card(await chooser.GetAsync(), "We Care Committee").DueSoonCount);

        await SaveAsync(small.Church, FineTuningKeys.DueSoon, 50, 2, 30);

        var card = Card(await chooser.GetAsync(), "We Care Committee");
        Assert.Equal(1, card.DueSoonCount);
    }

    [Fact]
    public async Task Raising_the_review_lead_lists_a_Circumstance_ten_days_from_its_review_date_on_Home()
    {
        var small = await SmallChurchAsync();
        await AddReviewCircumstanceAsync(small.Church, small.Bram, "In hospital", reviewInDays: 10);
        var home = Reader(small.Church).GetRequiredService<IGetHomeService>();
        Assert.Empty((await home.GetAsync()).ToDecide!.Review);

        await SaveAsync(small.Church, FineTuningKeys.CircumstanceReview, 14);

        Assert.Single((await home.GetAsync()).ToDecide!.Review);
    }

    /// <summary>Makes the Services of the pages that read the values, called as the church's Admin.</summary>
    private IServiceProvider Reader(TestChurch church)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, church.AdminLoginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsCareList();
        services.AddChurchConnectionsHome();
        var provider = services.BuildServiceProvider();
        readers.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    private static CareListTeamCard Card(CareListTeamChooser chooser, string name) =>
        chooser.YourTeams.Concat(chooser.OtherTeams).Single(c => c.Name == name);
}
