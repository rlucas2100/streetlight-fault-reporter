using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Data;
using StreetlightReports.Domain;
using StreetlightReports.Services;

namespace StreetlightReports.Pages.Staff;

/// <summary>The triage queue. Only staff can reach it (see AuthorizeFolder in Program.cs).</summary>
public class IndexModel(AppDbContext db) : PageModel
{
    /// <summary>?status=Received. SupportsGet lets [BindProperty] read the query string.</summary>
    [BindProperty(SupportsGet = true)]
    public ReportStatus? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Search { get; set; }

    public IReadOnlyList<QueueRow> Reports { get; private set; } = [];

    public IReadOnlyDictionary<ReportStatus, int> Counts { get; private set; } = new Dictionary<ReportStatus, int>();

    public int TotalCount => Counts.Values.Sum();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // Ignore made-up values such as ?status=99.
        if (Status is { } requested && !Enum.IsDefined(requested))
        {
            Status = null;
        }

        // SELECT Status, COUNT(*) FROM FaultReports GROUP BY Status
        Counts = await db.FaultReports
            .GroupBy(r => r.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);

        // Build the query step by step; nothing runs until ToListAsync (like Eloquent's ->get()).
        var query = db.FaultReports.AsNoTracking().Matching(Search);
        if (Status is { } wanted)
        {
            query = query.Where(r => r.Status == wanted);
        }

        Reports = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new QueueRow(r.Reference, r.StreetName, r.Landmark, r.FaultType, r.Status, r.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public sealed record QueueRow(
        string Reference,
        string StreetName,
        string Landmark,
        FaultType FaultType,
        ReportStatus Status,
        DateTime CreatedAtUtc);
}
