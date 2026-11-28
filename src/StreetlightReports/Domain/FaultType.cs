namespace StreetlightReports.Domain;

/// <summary>What the resident tells us is wrong with the light.</summary>
/// <remarks>
/// The numbers start at 1 so that an uninitialised value (0) is never a real fault type.
/// EF Core stores the name ("LightOut") rather than the number; see <c>AppDbContext</c>.
/// </remarks>
public enum FaultType
{
    LightOut = 1,
    Flickering = 2,
    OnDuringDaylight = 3,
}

public static class FaultTypeExtensions
{
    /// <summary>The words residents and staff see on screen.</summary>
    public static string DisplayName(this FaultType faultType) => faultType switch
    {
        FaultType.LightOut => "Light out",
        FaultType.Flickering => "Flickering",
        FaultType.OnDuringDaylight => "On during daylight",
        _ => faultType.ToString(),
    };

    /// <summary>A short explanation shown under each choice on the report form.</summary>
    public static string Hint(this FaultType faultType) => faultType switch
    {
        FaultType.LightOut => "It does not come on at night.",
        FaultType.Flickering => "It keeps going on and off.",
        FaultType.OnDuringDaylight => "It stays on when it is light.",
        _ => "",
    };

    /// <summary>The pixel art used for this fault type.</summary>
    public static string SpriteName(this FaultType faultType) => faultType switch
    {
        FaultType.LightOut => "lamp-out",
        FaultType.Flickering => "lamp-flicker",
        FaultType.OnDuringDaylight => "lamp-day",
        _ => "lamp-out",
    };
}
