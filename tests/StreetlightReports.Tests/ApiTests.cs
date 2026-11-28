using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace StreetlightReports.Tests;

/// <summary>The public JSON API.</summary>
public class ApiTests(TestAppFactory app) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task Listing_reports_returns_camel_case_json_without_descriptions()
    {
        await app.CreateReportAsync("Api List Road");

        var response = await app.CreateBrowser().GetAsync("/api/reports");
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"streetName\":\"Api List Road\"", json);
        Assert.Contains("\"status\":\"received\"", json);
        Assert.Contains("\"faultType\":\"lightOut\"", json);
        Assert.DoesNotContain("description", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Created by a test.", json);
    }

    [Fact]
    public async Task Listing_reports_can_filter_by_status()
    {
        await app.CreateReportAsync("Api Filter Road");

        var received = await app.CreateBrowser().GetStringAsync("/api/reports?status=received");
        var resolved = await app.CreateBrowser().GetStringAsync("/api/reports?status=resolved");

        Assert.Contains("Api Filter Road", received);
        Assert.DoesNotContain("Api Filter Road", resolved);
    }

    [Fact]
    public async Task An_unknown_status_filter_is_a_validation_problem()
    {
        var response = await app.CreateBrowser().GetAsync("/api/reports?status=purple");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Status must be received, inProgress or resolved.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task One_report_can_be_fetched_by_reference_in_any_case()
    {
        var reference = await app.CreateReportAsync("Api Detail Road");

        var report = await app.CreateBrowser().GetFromJsonAsync<JsonElement>($"/api/reports/{reference.ToLowerInvariant()}");

        Assert.Equal(reference, report.GetProperty("reference").GetString());
        Assert.Equal("received", report.GetProperty("history")[0].GetProperty("status").GetString());
        Assert.EndsWith("Z", report.GetProperty("reportedAt").GetString());
    }

    [Fact]
    public async Task An_unknown_reference_is_a_404_problem()
    {
        var response = await app.CreateBrowser().GetAsync("/api/reports/SL-NOPE22");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("There is no report with the reference SL-NOPE22.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_valid_report_is_created_with_a_location_header()
    {
        var response = await app.CreateBrowser().PostAsJsonAsync("/api/reports", new
        {
            streetName = "Api Create Road",
            landmark = "Opposite the bus garage",
            lampPostNumber = "gl 44",
            faultType = "flickering",
        });
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var reference = created.GetProperty("reference").GetString();
        Assert.Equal($"/api/reports/{reference}", response.Headers.Location?.OriginalString);
        Assert.Equal("GL 44", created.GetProperty("lampPostNumber").GetString());
        Assert.Equal("flickering", created.GetProperty("faultType").GetString());
    }

    [Fact]
    public async Task An_invalid_report_lists_every_problem()
    {
        var response = await app.CreateBrowser().PostAsJsonAsync("/api/reports", new
        {
            streetName = "",
            landmark = "Somewhere",
            lampPostNumber = "<script>",
            faultType = "lightOut",
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Enter the name of the street", body);
        Assert.Contains("Lamp post number must only include", body);
    }

    [Fact]
    public async Task Unreadable_json_gets_a_400_without_leaking_a_stack_trace()
    {
        var response = await app.CreateBrowser().PostAsJsonAsync("/api/reports", new
        {
            streetName = "A",
            landmark = "B",
            faultType = 99,
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body);
    }

    [Fact]
    public async Task The_public_history_hides_staff_names_and_notes()
    {
        var reference = await app.CreateReportAsync("Api Privacy Road");
        var staff = await app.CreateSignedInStaffBrowserAsync();
        await staff.SubmitFormAsync($"/staff/reports/{reference}", new()
        {
            ["Update.ExpectedStatus"] = "Received",
            ["Update.Note"] = "Internal note about the contractor",
        });

        var json = await app.CreateBrowser().GetStringAsync($"/api/reports/{reference}");

        Assert.Contains("\"status\":\"inProgress\"", json);
        Assert.DoesNotContain(TestAppFactory.StaffEmail, json);
        Assert.DoesNotContain("Internal note", json);
    }

    [Fact]
    public async Task The_api_is_described_by_an_openapi_document()
    {
        var document = await app.CreateBrowser().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.StartsWith("3.", document.GetProperty("openapi").GetString());
        Assert.True(document.GetProperty("paths").TryGetProperty("/api/reports/{reference}", out _));
    }
}
