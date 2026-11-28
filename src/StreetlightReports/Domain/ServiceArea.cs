namespace StreetlightReports.Domain;

/// <summary>
/// The area this service covers: the London Boroughs of Wandsworth and Richmond upon Thames,
/// drawn as a simple rectangle. Pins outside it are rejected, and the maps cannot be moved far
/// beyond it.
/// </summary>
/// <remarks>
/// A real council would check against the official borough boundaries (for example with
/// PostGIS or SQL Server's geography type). A rectangle keeps this demo simple.
/// </remarks>
public static class ServiceArea
{
    public const double South = 51.400;
    public const double West = -0.400;
    public const double North = 51.495;
    public const double East = -0.100;

    /// <summary>
    /// What the maps show when they first open: Balham in the east, Wandsworth in the middle
    /// and Richmond in the west.
    /// </summary>
    public static readonly double[][] StartView = [[51.432, -0.310], [51.470, -0.145]];

    public static readonly double[][] Bounds = [[South, West], [North, East]];

    public static bool Contains(double latitude, double longitude) =>
        latitude is >= South and <= North && longitude is >= West and <= East;
}
