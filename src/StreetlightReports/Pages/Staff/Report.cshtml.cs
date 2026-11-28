using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Data;
using StreetlightReports.Domain;
using StreetlightReports.Infrastructure;
using StreetlightReports.Services;

namespace StreetlightReports.Pages.Staff;

/// <summary>One report, its history, and the form that moves it to the next status.</summary>
public class ReportModel(AppDbContext db, FaultReportService reports) : PageModel
{
    public static readonly IReadOnlyList<ErrorSummaryField> ErrorFields = [new("Update.Note", "Update_Note")];

    public FaultReport Report { get; private set; } = null!;

    public IReadOnlyList<StatusChange> History { get; private set; } = [];

    [BindProperty(Name = "Update")]
    public StatusUpdateInput Update { get; set; } = new();

    // GET /staff/reports/SL-7K4M2Q (the {reference} route value arrives as a parameter)
    public async Task<IActionResult> OnGetAsync(string reference, CancellationToken cancellationToken) =>
        await TryLoadAsync(reference, cancellationToken) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAsync(string reference, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await TryLoadAsync(reference, cancellationToken) ? Page() : NotFound();
        }

        reference = ReferenceGenerator.Normalise(reference);
        var expected = Update.ExpectedStatus!.Value;
        var outcome = await reports.MoveToNextStatusAsync(
            reference, expected, User.Identity?.Name ?? "Unknown staff member", Update.Note, cancellationToken);

        switch (outcome)
        {
            case StatusChangeOutcome.NotFound:
                return NotFound();
            case StatusChangeOutcome.Moved:
                var newStatus = expected.Next()!.Value.DisplayName().ToLowerInvariant();
                TempData["Success"] = $"Report {reference} is now {newStatus}.";
                break;
            case StatusChangeOutcome.ChangedBySomeoneElse:
                TempData["Notice"] = "Someone else updated this report while you had it open. Check the latest status below before you try again.";
                break;
            case StatusChangeOutcome.AlreadyResolved:
                TempData["Notice"] = "This report is already resolved.";
                break;
        }

        // Post/Redirect/Get, so refreshing the page cannot submit the change twice.
        return RedirectToPage(new { reference });
    }

    private async Task<bool> TryLoadAsync(string reference, CancellationToken cancellationToken)
    {
        // Include = eager loading, one query for the report and its history
        // (Laravel: FaultReport::with('statusChanges')).
        var normalised = ReferenceGenerator.Normalise(reference);
        var report = await db.FaultReports
            .AsNoTracking()
            .Include(r => r.StatusChanges)
            .SingleOrDefaultAsync(r => r.Reference == normalised, cancellationToken);

        if (report is null)
        {
            return false;
        }

        Report = report;
        History = report.StatusChanges.OrderBy(change => change.ChangedAtUtc).ToList();
        return true;
    }
}

public sealed class StatusUpdateInput
{
    /// <summary>The status the staff member could see when they pressed the button.</summary>
    [Required]
    public ReportStatus? ExpectedStatus { get; set; }

    [StringLength(500, ErrorMessage = "Note must be 500 characters or fewer")]
    public string? Note { get; set; }
}
