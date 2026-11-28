using System.Text.Json;
using StreetlightReports.Domain;

namespace StreetlightReports.Infrastructure;

/// <summary>
/// Settings shared by the C# and the map JavaScript. They are written into the page once (see
/// Pages/Shared/_MapAssets.cshtml), so there is a single source of truth.
/// </summary>
public static class MapSettings
{
    /// <summary>OpenStreetMap's own tile server. Also allowed in the Content Security Policy.</summary>
    public const string TileServer = "https://tile.openstreetmap.org";

    public const string TileUrl = TileServer + "/{z}/{x}/{y}.png";

    /// <summary>OpenStreetMap's licence requires this credit on every map.</summary>
    public const string Attribution =
        "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a> contributors";

    public static string ServiceAreaJson => JsonSerializer.Serialize(ServiceArea.Bounds);

    public static string StartViewJson => JsonSerializer.Serialize(ServiceArea.StartView);
}
