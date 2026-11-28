using System.Globalization;

namespace StreetlightReports.Infrastructure;

/// <summary>
/// We store every time in UTC and only convert to UK time (GMT or BST) for display.
/// Formats follow the GOV.UK style guide, for example "28 November 2026 at 9:14pm".
/// </summary>
public static class UkTime
{
    private static readonly TimeZoneInfo London = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
    private static readonly CultureInfo British = CultureInfo.GetCultureInfo("en-GB");

    public static DateTime ToLondon(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), London);

    /// <summary>"28 November 2026 at 9:14pm"</summary>
    public static string Long(DateTime utc)
    {
        var local = ToLondon(utc);
        return $"{local.ToString("d MMMM yyyy", British)} at {ClockTime(local)}";
    }

    /// <summary>"28 Nov 2026, 9:14pm"</summary>
    public static string Short(DateTime utc)
    {
        var local = ToLondon(utc);
        return $"{local.ToString("d MMM yyyy", British)}, {ClockTime(local)}";
    }

    /// <summary>Machine-readable value for the datetime attribute of a &lt;time&gt; element.</summary>
    public static string Iso(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mmZ", CultureInfo.InvariantCulture);

    private static string ClockTime(DateTime local) => (local.Hour, local.Minute) switch
    {
        (0, 0) => "midnight",
        (12, 0) => "midday",
        _ => local.ToString("h:mm", CultureInfo.InvariantCulture) + (local.Hour < 12 ? "am" : "pm"),
    };
}
