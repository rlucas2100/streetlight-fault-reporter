using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Data;
using StreetlightReports.Domain;
using StreetlightReports.Infrastructure;
using StreetlightReports.Services;

namespace StreetlightReports.Api;

/// <summary>
/// A small public JSON API: open data about reported faults, a status lookup by reference,
/// and an endpoint other systems can use to submit a report.
/// Laravel equivalent: closures in routes/api.php.
/// </summary>
public static class ReportsApi
{
    private const int MaxResults = 100;

    public static IEndpointRouteBuilder MapReportsApi(this IEndpointRouteBuilder app)
    {
        var reports = app.MapGroup("/api/reports").WithTags("Reports");

        reports.MapGet("/", ListReportsAsync)
            .WithName("ListReports")
            .WithSummary("List reported faults, newest first")
            .WithDescription(
                "Returns up to 100 reports. Filter with ?status=received, inProgress or resolved. " +
                "Descriptions are left out because residents may type personal details into them.");

        reports.MapGet("/{reference}", GetReportAsync)
            .WithName("GetReport")
            .WithSummary("Get one report and its status history")
            .ProducesProblem(StatusCodes.Status404NotFound);

        reports.MapPost("/", CreateReportAsync)
            .WithName("CreateReport")
            .WithSummary("Report a streetlight fault")
            .ProducesValidationProblem()
            .RequireRateLimiting(RateLimiting.Submissions);

        return app;
    }

    // GET /api/reports?status=inProgress
    private static async Task<Results<Ok<ReportSummary[]>, ValidationProblem>> ListReportsAsync(
        string? status,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var query = db.FaultReports.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ReportStatus>(status, ignoreCase: true, out var wanted) || !Enum.IsDefined(wanted))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["status"] = ["Status must be received, inProgress or resolved."],
                });
            }

            query = query.Where(r => r.Status == wanted);
        }

        // Select only the columns we need: EF Core turns this into a narrow SELECT.
        var results = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(MaxResults)
            .Select(r => new ReportSummary(
                r.Reference, r.Status, r.FaultType, r.StreetName, r.Landmark, r.LampPostNumber,
                r.CreatedAtUtc, r.LastUpdatedAtUtc))
            .ToArrayAsync(cancellationToken);

        return TypedResults.Ok(results);
    }

    // GET /api/reports/SL-7K4M2Q
    private static async Task<Results<Ok<ReportDetails>, ProblemHttpResult>> GetReportAsync(
        string reference,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var normalised = ReferenceGenerator.Normalise(reference);
        var report = await db.FaultReports
            .AsNoTracking()
            .Include(r => r.StatusChanges)
            .SingleOrDefaultAsync(r => r.Reference == normalised, cancellationToken);

        if (report is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Report not found",
                detail: $"There is no report with the reference {normalised}.");
        }

        return TypedResults.Ok(ReportDetails.From(report));
    }

    // POST /api/reports
    // The body is validated before this runs (AddValidation in Program.cs): an invalid
    // report gets a 400 response listing each problem, and this method is never called.
    private static async Task<Created<ReportDetails>> CreateReportAsync(
        ReportInput input,
        FaultReportService service,
        CancellationToken cancellationToken)
    {
        var report = await service.SubmitAsync(input, cancellationToken);
        return TypedResults.Created($"/api/reports/{report.Reference}", ReportDetails.From(report));
    }
}
