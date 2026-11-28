namespace StreetlightReports.Domain;

/// <summary>
/// One row in a report's history: the status moved from A to B, at this time, by this person.
/// Rows are only ever added, never edited, so the history is a reliable audit trail.
/// </summary>
public class StatusChange
{
    /// <summary>Recorded as <see cref="ChangedBy"/> when a resident submits the form.</summary>
    public const string Resident = "Resident (online form)";

    public int Id { get; set; }

    /// <summary>Foreign key to FaultReports.Id.</summary>
    public int FaultReportId { get; set; }

    /// <summary>Null for the first entry, when the report is created.</summary>
    public ReportStatus? FromStatus { get; set; }

    public ReportStatus ToStatus { get; set; }

    public DateTime ChangedAtUtc { get; set; }

    /// <summary>
    /// A copy of the staff member's email (or <see cref="Resident"/>) taken at the time,
    /// so the history still reads correctly if that account is later removed.
    /// </summary>
    public required string ChangedBy { get; set; }

    /// <summary>An optional note from staff, for example "Crew booked for Thursday".</summary>
    public string? Note { get; set; }
}
