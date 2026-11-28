using System.Text.Json.Serialization;
using StreetlightReports.Domain;

namespace StreetlightReports.Api;

// These records are the shape of the JSON. Keeping them separate from the database
// entities means we choose exactly what is public. (Laravel: API Resources.)

/// <summary>Where the resident put the pin. Null when they did not use the map.</summary>
public sealed record MapLocation(double Latitude, double Longitude)
{
    public static MapLocation? From(double? latitude, double? longitude) =>
        latitude is { } lat && longitude is { } lng ? new MapLocation(lat, lng) : null;
}

/// <summary>A report in the public list. The free-text description is deliberately left out.</summary>
public sealed record ReportSummary(
    string Reference,
    ReportStatus Status,
    FaultType FaultType,
    string StreetName,
    string Landmark,
    string? LampPostNumber,
    MapLocation? Location,
    DateTime ReportedAt,
    DateTime LastUpdatedAt);

/// <summary>One report with its public status history.</summary>
public sealed record ReportDetails(
    string Reference,
    ReportStatus Status,
    FaultType FaultType,
    string StreetName,
    string Landmark,
    string? LampPostNumber,
    MapLocation? Location,
    DateTime ReportedAt,
    DateTime LastUpdatedAt,
    IReadOnlyList<StatusHistoryEntry> History)
{
    public static ReportDetails From(FaultReport report) => new(
        report.Reference,
        report.Status,
        report.FaultType,
        report.StreetName,
        report.Landmark,
        report.LampPostNumber,
        MapLocation.From(report.Latitude, report.Longitude),
        report.CreatedAtUtc,
        report.LastUpdatedAtUtc,
        report.StatusChanges
            .OrderBy(change => change.ChangedAtUtc)
            .Select(change => new StatusHistoryEntry(change.ToStatus, change.ChangedAtUtc))
            .ToList());
}

/// <summary>What changed and when. Staff names and internal notes stay private.</summary>
public sealed record StatusHistoryEntry(ReportStatus Status, DateTime ChangedAt);

// ---------------------------------------------------------------------------------------------
// GeoJSON (RFC 7946): the standard format for map data. Leaflet, QGIS and open data portals
// can all read it directly.
// ---------------------------------------------------------------------------------------------

public sealed record GeoJsonFeatureCollection(IReadOnlyList<GeoJsonFeature> Features)
{
    [JsonPropertyOrder(-1)]
    public string Type => "FeatureCollection";
}

public sealed record GeoJsonFeature(GeoJsonPoint Geometry, ReportFeatureProperties Properties)
{
    [JsonPropertyOrder(-1)]
    public string Type => "Feature";
}

public sealed record GeoJsonPoint([property: JsonIgnore] double Latitude, [property: JsonIgnore] double Longitude)
{
    [JsonPropertyOrder(-1)]
    public string Type => "Point";

    /// <summary>
    /// GeoJSON puts longitude first, as [x, y]. Leaflet and most APIs take latitude first,
    /// so mixing the two up is a classic bug that puts every pin in the wrong place.
    /// </summary>
    public double[] Coordinates => [Longitude, Latitude];
}

/// <summary>
/// The report details carried by each map point, including ready-made display names so map
/// pop-ups do not need their own copy of the wording.
/// </summary>
public sealed record ReportFeatureProperties(
    string Reference,
    ReportStatus Status,
    string StatusName,
    FaultType FaultType,
    string FaultTypeName,
    string StreetName,
    string Landmark,
    string? LampPostNumber,
    DateTime ReportedAt,
    DateTime LastUpdatedAt);
