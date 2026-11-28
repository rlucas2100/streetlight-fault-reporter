using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Data;
using StreetlightReports.Domain;

namespace StreetlightReports.Pages.Report;

public class ConfirmationModel(AppDbContext db) : PageModel
{
    public const string ReferenceKey = "SubmittedReference";

    public FaultReport? Report { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // The reference comes from TempData, which lives in an encrypted, tamper-proof cookie.
        // There is no reference in the URL, so nobody can view other people's reports by
        // changing it (OWASP: broken access control). Peek keeps the value, so a refresh still works.
        if (TempData.Peek(ReferenceKey) is string reference)
        {
            Report = await db.FaultReports
                .AsNoTracking()
                .SingleOrDefaultAsync(r => r.Reference == reference, cancellationToken);
        }
    }
}
