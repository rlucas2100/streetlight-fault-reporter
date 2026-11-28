using System.Net;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Domain;

namespace StreetlightReports.Tests;

/// <summary>Signing in, the triage queue and moving reports through their statuses.</summary>
public class StaffAreaTests(TestAppFactory app) : IClassFixture<TestAppFactory>
{
    [Theory]
    [InlineData("/staff")]
    [InlineData("/staff/reports/SL-ABCDEF")]
    public async Task Staff_pages_send_signed_out_visitors_to_sign_in(string url)
    {
        var response = await app.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/staff/sign-in?ReturnUrl=", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData(TestAppFactory.StaffEmail, "wrong-password-entirely")]
    [InlineData("nobody@example.org", "wrong-password-entirely")]
    public async Task A_failed_sign_in_gives_the_same_message_whether_or_not_the_account_exists(string email, string password)
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/staff/sign-in", new()
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
        });
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Enter a correct email address and password.", html);
    }

    [Fact]
    public async Task Sign_in_sets_a_secure_cookie_and_ignores_return_urls_to_other_sites()
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/staff/sign-in", new()
        {
            ["Input.Email"] = TestAppFactory.StaffEmail,
            ["Input.Password"] = TestAppFactory.StaffPassword,
            ["ReturnUrl"] = "https://evil.example/phishing",
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/staff", response.Headers.Location?.OriginalString);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-Staff="));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_queue_can_be_filtered_by_status_and_searched()
    {
        await app.CreateReportAsync("Queue Search Road");
        var resolved = await app.CreateReportAsync("Queue Resolved Road");
        var browser = await app.CreateSignedInStaffBrowserAsync();
        await MoveAsync(browser, resolved, "Received");
        await MoveAsync(browser, resolved, "InProgress");

        var received = await browser.GetStringAsync("/staff?status=Received&q=queue");
        var done = await browser.GetStringAsync("/staff?status=Resolved&q=QUEUE");

        Assert.Contains("Queue Search Road", received);
        Assert.DoesNotContain("Queue Resolved Road", received);
        Assert.Contains("Queue Resolved Road", done);
        Assert.DoesNotContain("Queue Search Road", done);
    }

    [Fact]
    public async Task Staff_can_move_a_report_through_every_status_with_a_note()
    {
        var reference = await app.CreateReportAsync("Status Walk Road");
        var browser = await app.CreateSignedInStaffBrowserAsync();

        var first = await MoveAsync(browser, reference, "Received", "Crew booked for Thursday night.");
        var page = await browser.GetStringAsync($"/staff/reports/{reference}");
        await MoveAsync(browser, reference, "InProgress");

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Contains($"Report {reference} is now in progress.", page);
        Assert.Contains("Crew booked for Thursday night.", page);

        var saved = await app.QueryAsync(db => db.FaultReports
            .Include(r => r.StatusChanges)
            .SingleAsync(r => r.Reference == reference));
        Assert.Equal(ReportStatus.Resolved, saved.Status);
        Assert.Equal(3, saved.StatusChanges.Count);
        Assert.All(saved.StatusChanges.Where(c => c.FromStatus is not null),
            change => Assert.Equal(TestAppFactory.StaffEmail, change.ChangedBy));
    }

    [Fact]
    public async Task A_change_based_on_an_out_of_date_page_does_nothing()
    {
        var reference = await app.CreateReportAsync("Stale Page Road");
        var browser = await app.CreateSignedInStaffBrowserAsync();
        await MoveAsync(browser, reference, "Received");

        // A second click from a page that still showed "Received".
        var stale = await MoveAsync(browser, reference, "Received");
        var page = await browser.GetStringAsync($"/staff/reports/{reference}");

        Assert.Equal(HttpStatusCode.Redirect, stale.StatusCode);
        Assert.Contains("Someone else updated this report", page);
        var saved = await app.QueryAsync(db => db.FaultReports
            .Include(r => r.StatusChanges)
            .SingleAsync(r => r.Reference == reference));
        Assert.Equal(ReportStatus.InProgress, saved.Status);
        Assert.Equal(2, saved.StatusChanges.Count);
    }

    [Fact]
    public async Task Report_pages_work_with_a_lower_case_reference()
    {
        var reference = await app.CreateReportAsync("Lower Case Road");
        var browser = await app.CreateSignedInStaffBrowserAsync();

        var response = await browser.GetAsync($"/staff/reports/{reference.ToLowerInvariant()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Signing_out_needs_a_post()
    {
        var browser = await app.CreateSignedInStaffBrowserAsync();

        // A plain link (GET) must not sign anyone out, or any website could do it with an <img> tag.
        await browser.GetAsync("/staff/sign-out");
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/staff")).StatusCode);

        // The header's sign-out button posts a form that carries the anti-forgery token.
        var page = await browser.GetStringAsync("/staff");
        var token = HttpClientFormExtensions.AntiforgeryToken(page);
        await browser.PostAsync("/staff/sign-out", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));

        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/staff")).StatusCode);
    }

    private static Task<HttpResponseMessage> MoveAsync(
        HttpClient browser, string reference, string expectedStatus, string? note = null)
    {
        var fields = new Dictionary<string, string> { ["Update.ExpectedStatus"] = expectedStatus };
        if (note is not null)
        {
            fields["Update.Note"] = note;
        }

        return browser.SubmitFormAsync($"/staff/reports/{reference}", fields);
    }
}
