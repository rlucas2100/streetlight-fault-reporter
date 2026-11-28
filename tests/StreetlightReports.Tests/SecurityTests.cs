using System.Net;
using System.Net.Http.Json;

namespace StreetlightReports.Tests;

/// <summary>Headers, error pages and other OWASP-related behaviour.</summary>
public class SecurityTests(TestAppFactory app) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task Every_page_sends_the_security_headers()
    {
        var response = await app.CreateBrowser().GetAsync("/");
        var headers = response.Headers;

        var policy = Assert.Single(headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("script-src 'self'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.DoesNotContain("unsafe-inline", policy);
        Assert.Equal("nosniff", Assert.Single(headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(headers.GetValues("X-Frame-Options")));
        Assert.Equal("strict-origin-when-cross-origin", Assert.Single(headers.GetValues("Referrer-Policy")));
    }

    [Fact]
    public async Task Pages_contain_no_inline_scripts_or_styles()
    {
        // The Content Security Policy would block them, so make sure none creep in.
        foreach (var url in new[] { "/", "/report", "/staff/sign-in", "/developers", "/accessibility", "/privacy" })
        {
            var html = await app.CreateBrowser().GetStringAsync(url);
            Assert.DoesNotMatch("<script(?![^>]*\\ssrc=)", html);
            Assert.DoesNotContain(" style=\"", html);
        }
    }

    [Fact]
    public async Task A_missing_page_gets_a_friendly_404()
    {
        var response = await app.CreateBrowser().GetAsync("/no-such-page");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
    }

    [Fact]
    public async Task A_missing_api_route_gets_json_rather_than_a_web_page()
    {
        var response = await app.CreateBrowser().GetAsync("/api/no-such-thing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}

/// <summary>Uses its own copy of the app, set to allow only 2 submissions.</summary>
public class RateLimitTests(RateLimitedAppFactory app) : IClassFixture<RateLimitedAppFactory>
{
    [Fact]
    public async Task Too_many_submissions_from_one_place_are_refused_with_429()
    {
        var client = app.CreateBrowser();
        var report = new { streetName = "Busy Road", landmark = "By the shop", faultType = "lightOut" };

        var first = await client.PostAsJsonAsync("/api/reports", report);
        var second = await client.PostAsJsonAsync("/api/reports", report);
        var third = await client.PostAsJsonAsync("/api/reports", report);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.True(third.Headers.RetryAfter is not null, "A 429 should say when to try again.");
        Assert.Equal("application/problem+json", third.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Reading_pages_is_never_rate_limited()
    {
        var client = app.CreateBrowser();

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/report")).StatusCode);
        }
    }
}
