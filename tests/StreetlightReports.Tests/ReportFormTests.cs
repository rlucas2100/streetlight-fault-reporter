using System.Net;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Domain;

namespace StreetlightReports.Tests;

/// <summary>The resident journey: start page, form, validation and confirmation.</summary>
public class ReportFormTests(TestAppFactory app) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task The_start_page_links_to_the_form_and_warns_about_emergencies()
    {
        var html = await app.CreateBrowser().GetStringAsync("/");

        Assert.Contains("<h1 class=\"hero__title\">Report a streetlight fault</h1>", html);
        Assert.Contains("href=\"/report\"", html);
        Assert.Contains("call 999", html);
    }

    [Fact]
    public async Task An_empty_form_shows_an_error_summary_and_marks_the_title()
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/report", new());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<title>Error: Tell us about the streetlight", html);
        Assert.Contains("There is a problem", html);
        Assert.Contains("<a href=\"#Input_StreetName\">Enter the name of the street</a>", html);
        Assert.Contains("<a href=\"#fault-type-LightOut\">Select what is wrong with the light</a>", html);
        Assert.DoesNotContain("Lamp post number must", html);
    }

    [Fact]
    public async Task Answers_are_kept_when_the_form_has_errors()
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Trinity Road",
            ["Input.FaultType"] = "Flickering",
        });
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("value=\"Trinity Road\"", html);
        Assert.Matches("id=\"fault-type-Flickering\"[^>]*checked", html);
    }

    [Fact]
    public async Task A_valid_report_without_a_lamp_post_number_is_saved_and_confirmed()
    {
        var browser = app.CreateBrowser();

        var response = await browser.SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Hildreth Street",
            ["Input.Landmark"] = "  Outside the market, by the bench  ",
            ["Input.FaultType"] = "OnDuringDaylight",
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/report/confirmation", response.Headers.Location?.OriginalString);

        var confirmation = await browser.GetStringAsync("/report/confirmation");
        var saved = await app.QueryAsync(db => db.FaultReports
            .Include(r => r.StatusChanges)
            .SingleAsync(r => r.StreetName == "Hildreth Street"));

        Assert.Contains(saved.Reference, confirmation);
        Assert.Contains("Outside the market, by the bench", confirmation);
        Assert.Equal("Outside the market, by the bench", saved.Landmark);
        Assert.Null(saved.LampPostNumber);
        Assert.Equal(FaultType.OnDuringDaylight, saved.FaultType);
        Assert.Equal(ReportStatus.Received, saved.Status);
        Assert.Single(saved.StatusChanges);
    }

    [Fact]
    public async Task Lamp_post_numbers_are_tidied_into_capitals()
    {
        await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Fernlea Road",
            ["Input.Landmark"] = "Outside number 3",
            ["Input.LampPostNumber"] = "  fr 12 ",
            ["Input.FaultType"] = "LightOut",
        });

        var saved = await app.QueryAsync(db => db.FaultReports.SingleAsync(r => r.StreetName == "Fernlea Road"));
        Assert.Equal("FR 12", saved.LampPostNumber);
    }

    [Fact]
    public async Task Extra_form_fields_cannot_set_the_status()
    {
        // Over-posting: an attacker adds fields that are not on the form.
        await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Overpost Avenue",
            ["Input.Landmark"] = "By the post box",
            ["Input.FaultType"] = "LightOut",
            ["Input.Status"] = "Resolved",
            ["Status"] = "Resolved",
            ["Input.Reference"] = "SL-HACKED",
        });

        var saved = await app.QueryAsync(db => db.FaultReports.SingleAsync(r => r.StreetName == "Overpost Avenue"));
        Assert.Equal(ReportStatus.Received, saved.Status);
        Assert.NotEqual("SL-HACKED", saved.Reference);
    }

    [Fact]
    public async Task A_made_up_fault_type_is_rejected()
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Made Up Lane",
            ["Input.Landmark"] = "Nowhere",
            ["Input.FaultType"] = "99",
        });

        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("<a href=\"#fault-type-LightOut\">Select one of the options</a>", html);
        Assert.DoesNotContain("is invalid", html);
        Assert.False(await app.QueryAsync(db => db.FaultReports.AnyAsync(r => r.StreetName == "Made Up Lane")));
    }

    [Fact]
    public async Task A_post_without_the_anti_forgery_token_is_refused()
    {
        var response = await app.CreateBrowser().PostAsync("/report", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.StreetName"] = "Forged Street",
            ["Input.Landmark"] = "Somewhere",
            ["Input.FaultType"] = "LightOut",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await app.QueryAsync(db => db.FaultReports.AnyAsync(r => r.StreetName == "Forged Street")));
    }

    [Fact]
    public async Task The_confirmation_page_shows_nothing_to_someone_who_has_not_sent_a_report()
    {
        var html = await app.CreateBrowser().GetStringAsync("/report/confirmation");

        Assert.Contains("We could not find your report", html);
        Assert.DoesNotContain("SL-", html);
    }
}
