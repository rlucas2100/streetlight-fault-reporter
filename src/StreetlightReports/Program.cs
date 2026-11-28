using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StreetlightReports.Api;
using StreetlightReports.Data;
using StreetlightReports.Infrastructure;
using StreetlightReports.Services;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
// 1. SERVICES
// Register everything the app needs with the dependency injection container.
// Laravel equivalent: the register() method of your service providers.
// =============================================================================

// Database: EF Core with SQLite. The lambda runs the first time a DbContext is needed,
// which lets the tests point the app at their own throwaway database.
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlite(DatabaseSetup.ResolveSqliteConnectionString(
        services.GetRequiredService<IConfiguration>(),
        services.GetRequiredService<IHostEnvironment>())));

// Staff accounts: ASP.NET Core Identity keeps users and roles in our database and
// handles password hashing, lockout and the sign-in cookie.
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        // Follow NCSC guidance: long passwords, no arbitrary "must contain a symbol" rules.
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Slow down password guessing: 5 wrong attempts locks the account for 15 minutes.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/staff/sign-in";
    options.AccessDeniedPath = "/error/403";
    options.Cookie.Name = "__Host-Staff";                     // __Host- prefix: HTTPS only, this site only
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;                           // JavaScript cannot read it
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(1);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(StaffAccess.Policy, policy => policy.RequireRole(StaffAccess.Role));

// Razor Pages. Everything in the /Staff folder needs a signed-in member of staff,
// except the sign-in page itself. (Laravel: Route::middleware('auth')->group(...).)
builder.Services
    .AddRazorPages(options =>
    {
        options.Conventions.AuthorizeFolder("/Staff", StaffAccess.Policy);
        options.Conventions.AllowAnonymousToPage("/Staff/SignIn");
    })
    // Validation happens on the server, with a GOV.UK-style error summary, so the
    // data-val-* attributes used by jQuery Validate are not needed in the HTML.
    .AddViewOptions(options => options.HtmlHelperOptions.ClientValidationEnabled = false)
    // Plain English when a value cannot be read at all, such as a choice that is not one of
    // the options (normally only seen when someone tampers with the form).
    .AddMvcOptions(options =>
    {
        options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(_ => "Select one of the options");
        options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, _) => "Select one of the options");

        // Run cross-field rules (IValidatableObject) even when a single field is already wrong,
        // so the error summary lists every problem at once instead of one round at a time.
        options.ValidateComplexTypesIfChildValidationFails = true;
    });

// Read and write numbers and dates the British way, whatever the server's own region settings.
// (The map sends coordinates such as 51.443993, which must not be read as 51443993.)
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    string[] cultures = ["en-GB"];
    options.SetDefaultCulture(cultures[0]).AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
});

// Harden the cookies ASP.NET Core sets for form tokens (CSRF) and TempData (flash messages).
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-Antiforgery";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.Configure<CookieTempDataProviderOptions>(options =>
{
    options.Cookie.Name = "__Host-TempData";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// JSON API: readable enum values ("lightOut" rather than 1), automatic validation of
// request bodies, standard error responses and an OpenAPI description at /openapi/v1.json.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddStreetlightRateLimiting();
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

// Our own classes. Scoped = one instance per HTTP request, shared by everything in that request.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<FaultReportService>();
builder.Services.AddScoped<DemoDataSeeder>();

// Calling another web service: a "typed client" (Laravel: a service class using the Http facade).
// IHttpClientFactory creates the HttpClient and reuses connections. Never "new HttpClient()" per request.
builder.Services.AddMemoryCache();
builder.Services.AddOptions<GeocodingOptions>().BindConfiguration("Geocoding");
builder.Services.AddHttpClient<IStreetFinder, NominatimStreetFinder>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<GeocodingOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(4);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-GB");
});

var app = builder.Build();

// =============================================================================
// 2. STARTUP
// Apply database migrations and add demo data. Laravel: php artisan migrate --seed.
// =============================================================================
await app.PrepareDatabaseAsync();

// =============================================================================
// 3. MIDDLEWARE PIPELINE
// Every request passes through these in order, and the response comes back out
// through them in reverse. Order matters. Laravel: the middleware stack.
// =============================================================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");   // a friendly error page, never a stack trace
    app.UseHsts();                       // tell browsers to only ever use HTTPS
}

app.UseFriendlyStatusCodePages();
app.UseHttpsRedirection();
app.UseSecurityHeaders();
app.UseRequestLocalization();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// =============================================================================
// 4. ENDPOINTS
// Razor Pages for people (HTML) and a minimal API for other systems (JSON).
// Laravel: routes/web.php and routes/api.php.
// =============================================================================
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapReportsApi();
app.MapOpenApi();

app.Run();
