using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Domain;

namespace StreetlightReports.Tests;

/// <summary>Iteration 2: map pins on the form and API, the GeoJSON layer, the staff map and street lookups.</summary>
public class MapTests(TestAppFactory app) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task The_report_form_has_a_map_that_only_appears_with_javascript()
    {
        var html = await app.CreateBrowser().GetStringAsync("/report");

        Assert.Matches("data-map-picker[^>]*hidden", html);
        Assert.Contains("name=\"Input.Latitude\"", html);
        // Static assets are fingerprinted for caching, e.g. /lib/leaflet/leaflet.abc123xyz.js
        Assert.Matches(@"/lib/leaflet/leaflet(\.[a-z0-9]+)?\.js", html);
    }

    [Fact]
    public async Task A_pin_from_the_form_is_saved_rounded_to_six_decimal_places()
    {
        await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Pinned Form Road",
            ["Input.Landmark"] = "By the pin",
            ["Input.FaultType"] = "LightOut",
            ["Input.Latitude"] = "51.44399312345",
            ["Input.Longitude"] = "-0.15224987654",
        });

        var saved = await app.QueryAsync(db => db.FaultReports.SingleAsync(r => r.StreetName == "Pinned Form Road"));
        Assert.Equal(51.443993, saved.Latitude!.Value, precision: 6);
        Assert.Equal(-0.15225, saved.Longitude!.Value, precision: 6);
    }

    [Fact]
    public async Task A_pin_outside_the_area_is_listed_with_every_other_problem()
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "",
            ["Input.Landmark"] = "Somewhere in Paris",
            ["Input.FaultType"] = "LightOut",
            ["Input.Latitude"] = "48.8566",
            ["Input.Longitude"] = "2.3522",
        });
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("<a href=\"#Input_StreetName\">Enter the name of the street</a>", html);
        Assert.Contains("<a href=\"#report-map\">Put the pin somewhere in Wandsworth or Richmond", html);
        // The pin is put back on the map for the resident to move (WCAG 3.3.7 Redundant Entry).
        Assert.Contains("value=\"48.8566\"", html);
    }

    [Fact]
    public async Task Half_a_pin_is_rejected()
    {
        var response = await app.CreateBrowser().SubmitFormAsync("/report", new()
        {
            ["Input.StreetName"] = "Half Pin Road",
            ["Input.Landmark"] = "By the pin",
            ["Input.FaultType"] = "LightOut",
            ["Input.Latitude"] = "51.44",
        });

        Assert.Contains("Put the pin on the map again, or remove it", await response.Content.ReadAsStringAsync());
        Assert.False(await app.QueryAsync(db => db.FaultReports.AnyAsync(r => r.StreetName == "Half Pin Road")));
    }

    [Fact]
    public async Task The_api_accepts_and_returns_a_location()
    {
        var response = await app.CreateBrowser().PostAsJsonAsync("/api/reports", new
        {
            streetName = "Api Pin Road",
            landmark = "Outside the town hall",
            faultType = "flickering",
            latitude = 51.457313,
            longitude = -0.190938,
        });
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var location = created.GetProperty("location");
        Assert.Equal(51.457313, location.GetProperty("latitude").GetDouble(), precision: 6);
        Assert.Equal(-0.190938, location.GetProperty("longitude").GetDouble(), precision: 6);
    }

    [Fact]
    public async Task The_api_rejects_a_location_outside_the_area()
    {
        var response = await app.CreateBrowser().PostAsJsonAsync("/api/reports", new
        {
            streetName = "Champs-Elysees",
            landmark = "Somewhere in Paris",
            faultType = "lightOut",
            latitude = 48.8566,
            longitude = 2.3522,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Wandsworth or Richmond", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_geojson_layer_has_only_pinned_reports_with_longitude_first()
    {
        var pinned = await app.CreateReportAsync("GeoJson Pinned Road", pin: new MapPin(51.445465, -0.152138));
        var unpinned = await app.CreateReportAsync("GeoJson Unpinned Road");

        var response = await app.CreateBrowser().GetAsync("/api/reports.geojson");
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var features = json.GetProperty("features").EnumerateArray().ToList();
        var feature = features.Single(f => f.GetProperty("properties").GetProperty("reference").GetString() == pinned);
        var coordinates = feature.GetProperty("geometry").GetProperty("coordinates");

        Assert.Equal("application/geo+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("FeatureCollection", json.GetProperty("type").GetString());
        Assert.Equal(-0.152138, coordinates[0].GetDouble(), precision: 6); // longitude
        Assert.Equal(51.445465, coordinates[1].GetDouble(), precision: 6); // latitude
        Assert.Equal("Light out", feature.GetProperty("properties").GetProperty("faultTypeName").GetString());
        Assert.DoesNotContain(features, f => f.GetProperty("properties").GetProperty("reference").GetString() == unpinned);
        Assert.DoesNotContain("Created by a test.", json.ToString()); // descriptions stay private
    }

    [Fact]
    public async Task The_staff_map_needs_sign_in_and_lists_reports_without_a_pin()
    {
        var unpinned = await app.CreateReportAsync("Staff Map Unpinned Road");

        var signedOut = await app.CreateBrowser().GetAsync("/staff/map");
        var staff = await app.CreateSignedInStaffBrowserAsync();
        var html = await staff.GetStringAsync("/staff/map");

        Assert.Equal(HttpStatusCode.Redirect, signedOut.StatusCode);
        Assert.Contains("data-staff-map", html);
        Assert.Contains("Reports without a pin", html);
        Assert.Contains(unpinned, html);
    }

    [Fact]
    public async Task The_street_lookup_suggests_a_street_for_a_pin()
    {
        var street = await app.CreateBrowser()
            .GetFromJsonAsync<JsonElement>("/api/streets/nearest?latitude=51.4440&longitude=-0.1522");

        Assert.Equal("Balham High Road", street.GetProperty("street").GetString());
        Assert.Equal("Balham", street.GetProperty("area").GetString());
        Assert.Contains("OpenStreetMap", street.GetProperty("attribution").GetString());
    }

    [Theory]
    [InlineData("latitude=48.8566&longitude=2.3522", HttpStatusCode.BadRequest)]  // outside the area
    [InlineData("latitude=51.4841&longitude=-0.2873", HttpStatusCode.NotFound)]   // the fake finds nothing here
    [InlineData("latitude=51.4440", HttpStatusCode.BadRequest)]                   // missing longitude
    public async Task The_street_lookup_refuses_or_reports_nothing_found(string query, HttpStatusCode expected)
    {
        var response = await app.CreateBrowser().GetAsync($"/api/streets/nearest?{query}");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Map_tiles_and_the_location_permission_are_allowed_but_nothing_else()
    {
        var response = await app.CreateBrowser().GetAsync("/report");
        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        var permissions = Assert.Single(response.Headers.GetValues("Permissions-Policy"));

        Assert.Contains("img-src 'self' https://tile.openstreetmap.org", policy);
        Assert.Contains("script-src 'self';", policy);
        Assert.Contains("geolocation=(self)", permissions);
        Assert.Contains("camera=()", permissions);
    }
}
