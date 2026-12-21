using ChurchConnections.Abstractions.Shell;
using ChurchConnections.Domain.Data;
using ChurchConnections.Web;
using ChurchConnections.Web.Client.Shell;
using ChurchConnections.Web.Development;

var builder = WebApplication.CreateBuilder(args);

// Pages are server-rendered. Components that need to be interactive opt in with a render mode and run as Interactive Server.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PageTrailState>();

// Until sign-in exists, everyone is an Admin. The sign-in issue replaces this registration.
builder.Services.AddScoped<IGetCurrentUserService, DevelopmentGetCurrentUserService>();

// The database. Migrations are never applied here: they are applied by the explicit "migrate" command.
var connectionString = builder.Configuration.GetConnectionString("ChurchConnections");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = builder.Environment.IsDevelopment()
        ? ChurchConnectionsContextFactory.DevelopmentConnectionString
        : throw new InvalidOperationException("The connection string 'ChurchConnections' is not set.");
}

builder.Services.AddChurchConnectionsDomain(connectionString);

// Until sign-in exists, every request is for the first church. The sign-in issue replaces this registration.
builder.Services.AddScoped<IGetCurrentChurchAndLoginProcessor, DevelopmentGetCurrentChurchAndLoginProcessor>();

var app = builder.Build();

if (await DatabaseCommands.RunAsync(args, app) is { } exitCode)
{
    return exitCode;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(PageTrailState).Assembly);

app.Run();

return 0;
