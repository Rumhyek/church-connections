// PROTOTYPE: navigation is settled (Shell D, "Three verbs"); the Care list direction is C ("One at a time"), the default; A, B and D stay switchable via ?variant= on /care-list?team=. Throwaway; see prototype/README.md.
using ChurchConnections.Prototype.Components;
using ChurchConnections.Prototype.Components.Prototype;
using ChurchConnections.Prototype.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<PrototypeVariantState>();
builder.Services.AddScoped<PrototypeSettings>();
builder.Services.AddScoped<CareListSession>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
