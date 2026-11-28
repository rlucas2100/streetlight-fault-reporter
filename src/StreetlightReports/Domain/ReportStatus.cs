namespace StreetlightReports.Domain;

/// <summary>Where a report is in the triage process.</summary>
public enum ReportStatus
{
    Received = 1,
    InProgress = 2,
    Resolved = 3,
}

public static class ReportStatusExtensions
{
    public static string DisplayName(this ReportStatus status) => status switch
    {
        ReportStatus.Received => "Received",
        ReportStatus.InProgress => "In progress",
        ReportStatus.Resolved => "Resolved",
        _ => status.ToString(),
    };

    /// <summary>
    /// The only status a report may move to next, or null once it is resolved.
    /// Keeping the rule in one place means the web page, the API and the tests all agree.
    /// </summary>
    public static ReportStatus? Next(this ReportStatus status) => status switch
    {
        ReportStatus.Received => ReportStatus.InProgress,
        ReportStatus.InProgress => ReportStatus.Resolved,
        _ => null,
    };

    /// <summary>The name used in the JSON API, for example "inProgress".</summary>
    public static string ApiName(this ReportStatus status) =>
        System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(status.ToString());

    /// <summary>A CSS-friendly name, for example "in-progress".</summary>
    public static string CssName(this ReportStatus status) => status switch
    {
        ReportStatus.Received => "received",
        ReportStatus.InProgress => "in-progress",
        ReportStatus.Resolved => "resolved",
        _ => "unknown",
    };
}
