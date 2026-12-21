using ChurchConnections.Abstractions.Shell;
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

var app = builder.Build();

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
