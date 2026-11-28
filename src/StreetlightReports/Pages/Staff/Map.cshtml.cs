using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Data;
using StreetlightReports.Domain;
using StreetlightReports.Services;

namespace StreetlightReports.Pages.Staff;

/// <summary>
/// The staff map. The pins are drawn by maps.js from the GeoJSON API. This page itself supplies
/// the filter tabs and a plain list of reports that have no pin, so nothing is map-only.
/// </summary>
public class MapModel(AppDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public ReportStatus? Status { get; set; }

    public IReadOnlyDictionary<ReportStatus, int> Counts { get; private set; } = new Dictionary<ReportStatus, int>();

    public int PinnedCount { get; private set; }

    public IReadOnlyList<UnpinnedRow> WithoutPin { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (Status is { } requested && !Enum.IsDefined(requested))
        {
            Status = null;
        }

        Counts = await db.FaultReports.CountByStatusAsync(cancellationToken);

        var query = db.FaultReports.AsNoTracking();
        if (Status is { } wanted)
        {
            query = query.Where(r => r.Status == wanted);
        }

        PinnedCount = await query.CountAsync(r => r.Latitude != null, cancellationToken);
        WithoutPin = await query
            .Where(r => r.Latitude == null)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new UnpinnedRow(r.Reference, r.StreetName, r.Landmark, r.Status))
            .ToListAsync(cancellationToken);
    }

    public sealed record UnpinnedRow(string Reference, string StreetName, string Landmark, ReportStatus Status);
}
