using StreetlightReports.Domain;

namespace StreetlightReports.Infrastructure;

// Small models passed to shared partial views (Laravel: the data you pass to @include).

/// <summary>The status filter tabs shared by the staff queue and the staff map.</summary>
public sealed record StatusFilterTabs(
    string Page,
    ReportStatus? Current,
    IReadOnlyDictionary<ReportStatus, int> Counts,
    string? Search = null)
{
    public int Total => Counts.Values.Sum();
}

/// <summary>A small map showing one report's pin.</summary>
/// <param name="PinStyle">"new", "received", "in-progress" or "resolved".</param>
/// <param name="Label">What the map shows, for screen reader users.</param>
public sealed record MiniMap(MapPin Pin, string PinStyle, string Label);
