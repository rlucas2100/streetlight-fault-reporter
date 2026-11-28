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
    private const int MaxMapResults = 500;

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

        // Outside the group: /api/reports.geojson, the usual way open data portals offer a map layer.
        app.MapGet("/api/reports.geojson", ReportsAsGeoJsonAsync)
            .WithTags("Reports")
            .WithName("ReportsGeoJson")
            .WithSummary("Reports that have a map pin, as GeoJSON")
            .WithDescription("Up to 500 reports, newest first. Accepts the same ?status= filter as the list.")
            .Produces<GeoJsonFeatureCollection>(contentType: "application/geo+json");

        // Used by the report form to suggest a street name for the pin. Not part of the public API.
        app.MapGet("/api/streets/nearest", NearestStreetAsync)
            .WithTags("Streets")
            .RequireRateLimiting(RateLimiting.StreetLookup)
            .ExcludeFromDescription();

        return app;
    }

    // GET /api/reports?status=inProgress
    private static async Task<Results<Ok<ReportSummary[]>, ValidationProblem>> ListReportsAsync(
        string? status,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!TryReadStatus(status, out var wanted, out var problem))
        {
            return problem;
        }

        var query = db.FaultReports.AsNoTracking();
        if (wanted is { } statusFilter)
        {
            query = query.Where(r => r.Status == statusFilter);
        }

        // Select only the columns we need: EF Core turns this into a narrow SELECT.
        var results = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(MaxResults)
            .Select(r => new ReportSummary(
                r.Reference, r.Status, r.FaultType, r.StreetName, r.Landmark, r.LampPostNumber,
                MapLocation.From(r.Latitude, r.Longitude), r.CreatedAtUtc, r.LastUpdatedAtUtc))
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

    // GET /api/reports.geojson?status=received
    private static async Task<Results<JsonHttpResult<GeoJsonFeatureCollection>, ValidationProblem>> ReportsAsGeoJsonAsync(
        string? status,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!TryReadStatus(status, out var wanted, out var problem))
        {
            return problem;
        }

        var query = db.FaultReports.AsNoTracking().Where(r => r.Latitude != null && r.Longitude != null);
        if (wanted is { } statusFilter)
        {
            query = query.Where(r => r.Status == statusFilter);
        }

        var rows = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(MaxMapResults)
            .Select(r => new
            {
                r.Reference, r.Status, r.FaultType, r.StreetName, r.Landmark, r.LampPostNumber,
                r.CreatedAtUtc, r.LastUpdatedAtUtc, Latitude = r.Latitude!.Value, Longitude = r.Longitude!.Value,
            })
            .ToListAsync(cancellationToken);

        var features = rows
            .Select(r => new GeoJsonFeature(
                new GeoJsonPoint(r.Latitude, r.Longitude),
                new ReportFeatureProperties(
                    r.Reference, r.Status, r.Status.DisplayName(), r.FaultType, r.FaultType.DisplayName(),
                    r.StreetName, r.Landmark, r.LampPostNumber, r.CreatedAtUtc, r.LastUpdatedAtUtc)))
            .ToList();

        return TypedResults.Json(new GeoJsonFeatureCollection(features), contentType: "application/geo+json");
    }

    // GET /api/streets/nearest?latitude=51.4440&longitude=-0.1522
    private static async Task<Results<Ok<NearestStreet>, NotFound, ValidationProblem>> NearestStreetAsync(
        double latitude,
        double longitude,
        IStreetFinder streets,
        CancellationToken cancellationToken)
    {
        // Only look up places we cover. This also stops the endpoint being used as a free,
        // general-purpose geocoder at our expense.
        if (!ServiceArea.Contains(latitude, longitude))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["location"] = ["The location must be in Wandsworth or Richmond."],
            });
        }

        var street = await streets.FindNearestStreetAsync(latitude, longitude, cancellationToken);
        return street is null ? TypedResults.NotFound() : TypedResults.Ok(street);
    }

    private static bool TryReadStatus(string? value, out ReportStatus? status, out ValidationProblem problem)
    {
        status = null;
        problem = null!;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (Enum.TryParse<ReportStatus>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
        {
            status = parsed;
            return true;
        }

        problem = TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            ["status"] = ["Status must be received, inProgress or resolved."],
        });
        return false;
    }
}
