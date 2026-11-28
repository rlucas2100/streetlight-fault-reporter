using Microsoft.EntityFrameworkCore;
using StreetlightReports.Data;
using StreetlightReports.Domain;

namespace StreetlightReports.Services;

public enum StatusChangeOutcome
{
    Moved,
    NotFound,
    AlreadyResolved,

    /// <summary>The report changed after the staff member loaded the page, so we did nothing.</summary>
    ChangedBySomeoneElse,
}

/// <summary>
/// The actions on fault reports, shared by the web pages and the JSON API so the rules
/// live in one place. Laravel equivalent: a service or action class.
/// </summary>
/// <remarks>
/// The constructor parameters are injected by ASP.NET Core's dependency injection
/// container, just as Laravel's container resolves type-hinted constructor arguments.
/// </remarks>
public sealed class FaultReportService(AppDbContext db, TimeProvider clock, ILogger<FaultReportService> logger)
{
    public async Task<FaultReport> SubmitAsync(ReportInput input, CancellationToken cancellationToken)
    {
        var report = FaultReport.Submit(
            reference: await NewReferenceAsync(cancellationToken),
            streetName: Tidy(input.StreetName)!,
            landmark: Tidy(input.Landmark)!,
            lampPostNumber: Tidy(input.LampPostNumber)?.ToUpperInvariant(),
            faultType: input.FaultType!.Value,
            description: Tidy(input.Description),
            pin: input.Pin?.Rounded(),
            nowUtc: clock.GetUtcNow().UtcDateTime);

        db.FaultReports.Add(report);

        // One SaveChanges = one transaction: the report and its first history row are saved together.
        await db.SaveChangesAsync(cancellationToken);

        // Log the reference only. Descriptions can contain personal details, so they stay out of logs.
        logger.LogInformation("Fault report {Reference} received", report.Reference);
        return report;
    }

    public async Task<StatusChangeOutcome> MoveToNextStatusAsync(
        string reference,
        ReportStatus expectedStatus,
        string changedBy,
        string? note,
        CancellationToken cancellationToken)
    {
        reference = ReferenceGenerator.Normalise(reference);
        var report = await db.FaultReports.SingleOrDefaultAsync(r => r.Reference == reference, cancellationToken);
        if (report is null)
        {
            return StatusChangeOutcome.NotFound;
        }

        // The form posts the status the staff member could see. If it has moved on since,
        // act on nothing rather than on stale information.
        if (report.Status != expectedStatus)
        {
            return StatusChangeOutcome.ChangedBySomeoneElse;
        }

        if (report.Status.Next() is not { } next)
        {
            return StatusChangeOutcome.AlreadyResolved;
        }

        var change = report.MoveTo(next, changedBy, Tidy(note), clock.GetUtcNow().UtcDateTime);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else saved a change between our read and our write (see IsConcurrencyToken).
            return StatusChangeOutcome.ChangedBySomeoneElse;
        }

        logger.LogInformation(
            "Report {Reference} moved from {From} to {To} by {User}",
            reference, change.FromStatus, change.ToStatus, changedBy);
        return StatusChangeOutcome.Moved;
    }

    /// <summary>
    /// A clash is extremely unlikely (30^6 = 729 million combinations) and the unique index is
    /// the real guarantee, but checking first means a clash costs a retry rather than an error.
    /// </summary>
    private async Task<string> NewReferenceAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var candidate = ReferenceGenerator.Create();
            if (!await db.FaultReports.AnyAsync(r => r.Reference == candidate, cancellationToken))
            {
                return candidate;
            }
        }
    }

    /// <summary>Trims spaces and turns blank answers into null.</summary>
    private static string? Tidy(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
