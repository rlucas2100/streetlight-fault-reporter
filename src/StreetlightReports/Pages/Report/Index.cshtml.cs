using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using StreetlightReports.Infrastructure;
using StreetlightReports.Services;

namespace StreetlightReports.Pages.Report;

/// <summary>
/// The report form. A PageModel is like a small controller for one page: OnGet answers
/// GET requests and OnPostAsync answers the form submission.
/// </summary>
[EnableRateLimiting(RateLimiting.Submissions)]
public class IndexModel(FaultReportService reports) : PageModel
{
    /// <summary>The fields in page order, so the error summary lists problems in the same order.</summary>
    public static readonly IReadOnlyList<ErrorSummaryField> ErrorFields =
    [
        new("Input.StreetName", "Input_StreetName"),
        new("Input.Landmark", "Input_Landmark"),
        new("Input.LampPostNumber", "Input_LampPostNumber"),
        new("Input.Latitude", "report-map"),
        new("Input.Longitude", "report-map"),
        new("Input.FaultType", "fault-type-LightOut"),
        new("Input.Description", "Input_Description"),
    ];

    /// <summary>
    /// [BindProperty] fills this from the posted form (Laravel: $request->validated()).
    /// Only ReportInput's properties can be bound, which prevents over-posting.
    /// </summary>
    /// <remarks>
    /// Naming the prefix explicitly means fields are always read as "Input.StreetName". Without
    /// it, a post with no "Input." fields at all makes ASP.NET Core fall back to an empty
    /// prefix, and the validation errors end up under different keys.
    /// </remarks>
    [BindProperty(Name = "Input")]
    public ReportInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Model binding has already run the validation attributes on ReportInput.
        if (!ModelState.IsValid)
        {
            // Show the form again with the errors and everything the resident typed
            // (WCAG 3.3.7 Redundant Entry: never make people re-enter what they gave us).
            return Page();
        }

        var report = await reports.SubmitAsync(Input, cancellationToken);

        // Post/Redirect/Get: redirecting after a successful POST means refreshing the
        // confirmation page cannot send the report twice. TempData carries the reference
        // across the redirect in an encrypted cookie (Laravel: redirect()->with()).
        TempData[ConfirmationModel.ReferenceKey] = report.Reference;
        return RedirectToPage("Confirmation");
    }
}
