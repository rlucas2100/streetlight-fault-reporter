using Microsoft.EntityFrameworkCore;
using StreetlightReports.Domain;

namespace StreetlightReports.Services;

/// <summary>Reusable query pieces. Laravel equivalent: local query scopes on a model.</summary>
public static class ReportQueries
{
    /// <summary>A case-insensitive "contains" search on the reference, street and landmark.</summary>
    /// <remarks>
    /// EF Core sends the search text as a SQL parameter, never as part of the SQL string,
    /// so it cannot be used for SQL injection. LIKE is used because SQLite's LIKE ignores
    /// case, whereas string.Contains becomes instr(), which does not.
    /// </remarks>
    public static IQueryable<FaultReport> Matching(this IQueryable<FaultReport> reports, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return reports;
        }

        var pattern = $"%{EscapeLikeWildcards(search.Trim())}%";
        return reports.Where(r =>
            EF.Functions.Like(r.Reference, pattern, @"\") ||
            EF.Functions.Like(r.StreetName, pattern, @"\") ||
            EF.Functions.Like(r.Landmark, pattern, @"\"));
    }

    /// <summary>Stops % and _ typed into the search box from acting as wildcards.</summary>
    private static string EscapeLikeWildcards(string term) =>
        term.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
