namespace StreetlightReports.Domain;

/// <summary>
/// Where a resident put the pin on the map. Latitude and longitude always travel together, so
/// a report can never end up with one without the other.
/// </summary>
/// <remarks>
/// A "record struct" is a small value type with value equality, ideal for a pair of numbers.
/// </remarks>
public readonly record struct MapPin(double Latitude, double Longitude)
{
    /// <summary>Six decimal places is about 10 cm: far more than a crew needs to find a lamp post.</summary>
    public MapPin Rounded() => new(Math.Round(Latitude, 6), Math.Round(Longitude, 6));

    /// <summary>A link that opens this spot in OpenStreetMap.</summary>
    public string OpenStreetMapUrl()
    {
        var lat = Latitude.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
        var lng = Longitude.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
        return $"https://www.openstreetmap.org/?mlat={lat}&mlon={lng}#map=18/{lat}/{lng}";
    }
}
