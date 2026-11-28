namespace StreetlightReports.Domain;

/// <summary>
/// A streetlight fault reported by a resident. EF Core maps this class to the
/// FaultReports table: each instance is one row, like an Eloquent model.
/// </summary>
public class FaultReport
{
    public int Id { get; set; }

    /// <summary>The reference we give the resident, for example SL-7K4M2Q.</summary>
    public required string Reference { get; set; }

    public required string StreetName { get; set; }

    /// <summary>Something nearby that helps a crew find the light in the dark.</summary>
    public required string Landmark { get; set; }

    /// <summary>Optional, because the plate is often unreadable at night.</summary>
    public string? LampPostNumber { get; set; }

    public FaultType FaultType { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// The current status. The setter is private, so the only way to change it is
    /// <see cref="MoveTo"/>, which also records the change in <see cref="StatusChanges"/>.
    /// </summary>
    public ReportStatus Status { get; private set; } = ReportStatus.Received;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime LastUpdatedAtUtc { get; private set; }

    /// <summary>The audit trail: one report has many status changes.</summary>
    public List<StatusChange> StatusChanges { get; private set; } = [];

    /// <summary>Creates a new report, including its first "Received" history entry.</summary>
    public static FaultReport Submit(
        string reference,
        string streetName,
        string landmark,
        string? lampPostNumber,
        FaultType faultType,
        string? description,
        DateTime nowUtc)
    {
        var report = new FaultReport
        {
            Reference = reference,
            StreetName = streetName,
            Landmark = landmark,
            LampPostNumber = lampPostNumber,
            FaultType = faultType,
            Description = description,
            CreatedAtUtc = nowUtc,
            LastUpdatedAtUtc = nowUtc,
        };

        report.StatusChanges.Add(new StatusChange
        {
            FromStatus = null,
            ToStatus = ReportStatus.Received,
            ChangedAtUtc = nowUtc,
            ChangedBy = StatusChange.Resident,
        });

        return report;
    }

    /// <summary>True when <paramref name="next"/> is the next step: Received, then In progress, then Resolved.</summary>
    public bool CanMoveTo(ReportStatus next) => Status.Next() == next;

    /// <summary>Moves the report on one step and records who did it, when, and why.</summary>
    /// <exception cref="InvalidOperationException">The move would skip a step or go backwards.</exception>
    public StatusChange MoveTo(ReportStatus next, string changedBy, string? note, DateTime nowUtc)
    {
        if (!CanMoveTo(next))
        {
            throw new InvalidOperationException(
                $"Report {Reference} cannot move from {Status.DisplayName()} to {next.DisplayName()}.");
        }

        var change = new StatusChange
        {
            FromStatus = Status,
            ToStatus = next,
            ChangedAtUtc = nowUtc,
            ChangedBy = changedBy,
            Note = note,
        };

        StatusChanges.Add(change);
        Status = next;
        LastUpdatedAtUtc = nowUtc;
        return change;
    }
}
