using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace StreetlightReports.Services;

/// <summary>The street nearest to a map pin, suggested to the resident.</summary>
public sealed record NearestStreet(string Street, string? Area)
{
    /// <summary>OpenStreetMap's licence (ODbL) requires credit wherever its data is shown.</summary>
    public string Attribution => "© OpenStreetMap contributors";
}

/// <summary>
/// Finds the street nearest to a point. Code depends on this interface rather than on
/// Nominatim directly, so the tests can swap in a fake and never touch the internet.
/// </summary>
public interface IStreetFinder
{
    Task<NearestStreet?> FindNearestStreetAsync(double latitude, double longitude, CancellationToken cancellationToken);
}

/// <summary>Settings from the "Geocoding" section of appsettings.json (Laravel: config/services.php).</summary>
public sealed class GeocodingOptions
{
    public string BaseUrl { get; set; } = "https://nominatim.openstreetmap.org/";

    /// <summary>
    /// Nominatim's usage policy asks every application to identify itself in the User-Agent.
    /// A real deployment should add contact details here.
    /// </summary>
    public string UserAgent { get; set; } = "StreetlightReportsDemo/1.0";
}

/// <summary>
/// Asks OpenStreetMap's Nominatim service which street a pin is on ("reverse geocoding").
/// Laravel equivalent: a service class that calls Http::get() inside Cache::remember().
/// </summary>
/// <remarks>
/// The HttpClient is created by IHttpClientFactory and configured in Program.cs, which reuses
/// connections properly. Answers are cached for a day, and the endpoint that calls this is rate
/// limited, to respect Nominatim's limit of one request per second for the whole app.
/// </remarks>
public sealed class NominatimStreetFinder(
    HttpClient http,
    IMemoryCache cache,
    ILogger<NominatimStreetFinder> logger) : IStreetFinder
{
    public async Task<NearestStreet?> FindNearestStreetAsync(
        double latitude, double longitude, CancellationToken cancellationToken)
    {
        // Round to 4 decimal places (about 10 metres), so nearby pins share one cached answer.
        var lat = Math.Round(latitude, 4);
        var lng = Math.Round(longitude, 4);
        var cacheKey = string.Create(CultureInfo.InvariantCulture, $"nearest-street:{lat}:{lng}");

        if (cache.TryGetValue(cacheKey, out NearestStreet? cached))
        {
            return cached;
        }

        var url = string.Create(CultureInfo.InvariantCulture,
            $"reverse?format=jsonv2&zoom=17&addressdetails=1&lat={lat}&lon={lng}");

        try
        {
            var response = await http.GetFromJsonAsync<NominatimReverseResponse>(url, cancellationToken);
            var address = response?.Address;
            var street = address?.Road ?? address?.Pedestrian;
            var result = street is null
                ? null
                : new NearestStreet(street, address!.Suburb ?? address.Neighbourhood ?? address.Town);

            cache.Set(cacheKey, result, TimeSpan.FromDays(1));
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null; // the resident moved the pin again, so nobody needs this answer
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            // A suggestion is a helpful extra, never essential: if the lookup fails or times out,
            // the form still works and the resident types the street name.
            logger.LogWarning(exception, "Nearest street lookup failed");
            return null;
        }
    }
}

// The small part of Nominatim's reply that we use. Everything else is ignored when reading the JSON.
internal sealed record NominatimReverseResponse(NominatimAddress? Address);

internal sealed record NominatimAddress(
    string? Road,
    string? Pedestrian,
    string? Suburb,
    string? Neighbourhood,
    string? Town);
