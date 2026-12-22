using ChurchConnections.Domain.PersonPage;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.CareSheet;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Home;
using ChurchConnections.Domain.Households;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.MyVisits;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Domain.Timelines;
using ChurchConnections.Web;
using ChurchConnections.Web.Access;
using ChurchConnections.Web.Client.LogConnection;
using ChurchConnections.Web.Client.Shell;
using ChurchConnections.Web.Development;
using ChurchConnections.Web.Insights;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Pages are server-rendered. Components that need to be interactive opt in with a render mode and run as Interactive Server.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton(TimeProvider.System);

// Azure App Service ends TLS in front of the application and says so in X-Forwarded-Proto. Without reading it the request
// looks like plain HTTP: redirects, absolute addresses and the Secure cookie would be wrong. The proxy is the platform's
// own front end, so its address is not known in advance and the default limit to known proxies is lifted.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddScoped<PageTrailState>();
builder.Services.AddScoped<ConnectionLoggedNotifier>();

// The database. Migrations are never applied here: they are applied by the explicit "migrate" command.
var connectionString = builder.Configuration.GetConnectionString("ChurchConnections");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = builder.Environment.IsDevelopment()
        ? ChurchConnectionsContextFactory.DevelopmentConnectionString
        : throw new InvalidOperationException("The connection string 'ChurchConnections' is not set.");
}

builder.Services.AddChurchConnectionsDomain(connectionString);

// Sign-in, Roles, authorization and field privacy. Durations and limits are the "Access" section of the configuration.
builder.Services.Configure<AccessOptions>(builder.Configuration.GetSection(AccessOptions.SectionName));
builder.Services.AddChurchConnectionsAccess();

// The Settings page's Services: the frame, its section summaries and each section's own.
builder.Services.AddChurchConnectionsSettings();

// Log a Connection: the form, the Visitee search, and saving, changing and removing a Connection.
builder.Services.AddChurchConnectionsLogConnection();

// The Person page's Services.
builder.Services.AddChurchConnectionsPersonPage();

// The Care list pages: the Team chooser, the Committee Care list and Assignments.
builder.Services.AddChurchConnectionsCareList();

// Home: what is waiting on the signed-in user.
builder.Services.AddChurchConnectionsHome();

// My visits, a Standing Team's Care list.
builder.Services.AddChurchConnectionsMyVisits();

// The Care sheet: IGetCareSheetService.
builder.Services.AddChurchConnectionsCareSheet();

// The People page's Services.
builder.Services.AddChurchConnectionsPeople();

// The Timelines page's Services and the Connection detail view's.
builder.Services.AddChurchConnectionsTimelines();

// The Households page: giving each Household of a Standing Team its Caregiver.
builder.Services.AddChurchConnectionsHouseholds();

// Insights: the Rule chooser, one Rule's comparisons, and the monthly Coverage counts with the scheduled task that saves them.
builder.Services.AddChurchConnectionsInsights();
builder.Services.AddHostedService<RecordCoverageCountsJob>();

// Email. The provider is not chosen, so only the development implementation exists, and it refuses to run in production:
// until a real implementation of ISendEmailProcessor is registered here, nobody can sign in to a deployed application.
builder.Services.AddDevelopmentEmail();

// Who is calling: read from the sign-in cookie, or from the circuit's authentication state.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IGetCurrentChurchAndLoginProcessor, ClaimsChurchAndLoginProcessor>();

// The long-lived device session: one persistent cookie, checked against the Login at the validation interval.
builder.Services.AddAuthentication(SessionClaims.Scheme)
    .AddCookie(SessionClaims.Scheme, options =>
    {
        options.Cookie.Name = ".ChurchConnections.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        // The 90-day session cookie is never sent over plain HTTP outside development (the development server has no TLS).
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.LoginPath = "/sign-in";
        options.ReturnUrlParameter = "returnUrl";
        options.AccessDeniedPath = "/not-permitted";
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = SessionValidation.ValidateAsync;
    });
builder.Services.AddOptions<CookieAuthenticationOptions>(SessionClaims.Scheme)
    .Configure<IOptions<AccessOptions>>((cookie, access) => cookie.ExpireTimeSpan = access.Value.SessionLifetime);

builder.Services.AddAuthorization(options =>
{
    // Every page requires a signed-in Login unless it says otherwise; a permission is added with [Authorize(Policy = ...)].
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    Policies.Add(options);
});
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, SessionRevalidatingAuthenticationStateProvider>();

var app = builder.Build();

if (await DatabaseCommands.RunAsync(args, app) is { } exitCode)
{
    return exitCode;
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// A Service that refuses a call fails in one way, which becomes a plain page and never a stack trace.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (NotPermittedException) when (!context.Response.HasStarted)
    {
        context.Response.Redirect("/not-permitted");
    }
});

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();

// Signing out ends the session on this device only.
app.MapPost("/sign-out", async (HttpContext context, IAntiforgery antiforgery) =>
{
    await antiforgery.ValidateRequestAsync(context);
    await context.SignOutAsync(SessionClaims.Scheme);
    return Results.Redirect("/signed-out");
}).AllowAnonymous();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(PageTrailState).Assembly);

app.Run();

return 0;
