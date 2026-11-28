using StreetlightReports.Domain;

namespace StreetlightReports.Api;

// These records are the shape of the JSON. Keeping them separate from the database
// entities means we choose exactly what is public. (Laravel: API Resources.)

/// <summary>A report in the public list. The free-text description is deliberately left out.</summary>
public sealed record ReportSummary(
    string Reference,
    ReportStatus Status,
    FaultType FaultType,
    string StreetName,
    string Landmark,
    string? LampPostNumber,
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
        report.CreatedAtUtc,
        report.LastUpdatedAtUtc,
        report.StatusChanges
            .OrderBy(change => change.ChangedAtUtc)
            .Select(change => new StatusHistoryEntry(change.ToStatus, change.ChangedAtUtc))
            .ToList());
}

/// <summary>What changed and when. Staff names and internal notes stay private.</summary>
public sealed record StatusHistoryEntry(ReportStatus Status, DateTime ChangedAt);
