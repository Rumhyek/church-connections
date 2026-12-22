using ChurchConnections.Web.Development;
using Microsoft.AspNetCore.Builder;

namespace ChurchConnections.Tests.Development;

/// <summary>
/// The host's explicit database commands. This is the one host seam under test: the guard that keeps the invented church
/// out of a deployed database is in the command, not in a Service, so it is checked here.
/// </summary>
public class DatabaseCommandsTests
{
    private static WebApplication AppIn(string environment) =>
        WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }).Build();

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task Loading_the_invented_church_is_refused_outside_Development_before_any_database_is_touched(string environment)
    {
        await using var app = AppIn(environment);

        var exitCode = await DatabaseCommands.RunAsync([DatabaseCommands.LoadInventedChurch], app);

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public async Task No_arguments_means_the_application_starts()
    {
        await using var app = AppIn("Production");

        Assert.Null(await DatabaseCommands.RunAsync([], app));
    }
}
