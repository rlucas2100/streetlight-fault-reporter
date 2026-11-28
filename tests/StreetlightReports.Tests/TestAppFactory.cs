using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StreetlightReports.Data;
using StreetlightReports.Domain;
using StreetlightReports.Services;

namespace StreetlightReports.Tests;

/// <summary>
/// Starts the real app in memory (no web server, no network) with its own throwaway SQLite
/// database. Laravel equivalent: the HTTP test helpers plus the RefreshDatabase trait.
/// </summary>
public class TestAppFactory : WebApplicationFactory<Program>
{
    public const string StaffEmail = "tester@example.org";
    public const string StaffPassword = "correct-horse-battery-staple";

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"streetlights-tests-{Guid.NewGuid():N}.db");

    /// <summary>High by default so ordinary tests never hit the limit.</summary>
    protected virtual int SubmissionLimit => 1000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Streetlights"] = $"Data Source={_databasePath}",
                ["DemoData:SeedReports"] = "false",
                ["DemoStaff:Email"] = StaffEmail,
                ["DemoStaff:Password"] = StaffPassword,
                ["RateLimiting:Submissions:PermitLimit"] = SubmissionLimit.ToString(),
                ["RateLimiting:SignIn:PermitLimit"] = "1000",
                ["RateLimiting:StreetLookup:PermitsPerSecond"] = "1000",
            }));

        // Never call the real Nominatim service from tests: swap in a fake street finder.
        builder.ConfigureTestServices(services => services.AddSingleton<IStreetFinder, FakeStreetFinder>());
    }

    /// <summary>A client that behaves like a browser: HTTPS, keeps cookies, and lets us check redirects.</summary>
    public HttpClient CreateBrowser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    /// <summary>Signs in through the real sign-in page, so the test also covers the form and cookie.</summary>
    public async Task<HttpClient> CreateSignedInStaffBrowserAsync()
    {
        var browser = CreateBrowser();
        var response = await browser.SubmitFormAsync("/staff/sign-in", new()
        {
            ["Input.Email"] = StaffEmail,
            ["Input.Password"] = StaffPassword,
        });
        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        return browser;
    }

    /// <summary>Adds a report straight through the service, for tests that start from an existing report.</summary>
    public async Task<string> CreateReportAsync(
        string street = "Test Street", FaultType faultType = FaultType.LightOut, MapPin? pin = null)
    {
        using var scope = Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FaultReportService>();
        var report = await service.SubmitAsync(new ReportInput
        {
            StreetName = street,
            Landmark = "By the test landmark",
            FaultType = faultType,
            Description = "Created by a test.",
            Latitude = pin?.Latitude,
            Longitude = pin?.Longitude,
        }, CancellationToken.None);
        return report.Reference;
    }

    /// <summary>Runs a query against the test database.</summary>
    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
            // A locked temp file is harmless; the OS cleans the temp folder.
        }
    }
}

/// <summary>Answers "Balham High Road" anywhere, except north of Kew where it finds nothing.</summary>
public sealed class FakeStreetFinder : IStreetFinder
{
    public Task<NearestStreet?> FindNearestStreetAsync(double latitude, double longitude, CancellationToken cancellationToken) =>
        Task.FromResult(latitude > 51.48 ? null : new NearestStreet("Balham High Road", "Balham"));
}

/// <summary>A copy of the app with a tiny submission limit, for the rate limiting test.</summary>
public sealed class RateLimitedAppFactory : TestAppFactory
{
    protected override int SubmissionLimit => 2;
}

public static partial class HttpClientFormExtensions
{
    /// <summary>
    /// Loads a page, copies its anti-forgery token into the form fields and posts them back,
    /// exactly as a browser would. Without the token, ASP.NET Core rejects the post.
    /// </summary>
    public static async Task<HttpResponseMessage> SubmitFormAsync(
        this HttpClient browser, string pageUrl, Dictionary<string, string> fields)
    {
        var page = await browser.GetStringAsync(pageUrl);
        fields["__RequestVerificationToken"] = AntiforgeryToken(page);
        return await browser.PostAsync(pageUrl, new FormUrlEncodedContent(fields));
    }

    public static string AntiforgeryToken(string html)
    {
        var match = TokenPattern().Match(html);
        Assert.True(match.Success, "The page has no anti-forgery token.");
        return match.Groups[1].Value;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}
