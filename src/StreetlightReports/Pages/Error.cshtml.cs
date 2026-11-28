using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace StreetlightReports.Pages;

/// <summary>
/// Friendly error pages. Unhandled exceptions arrive at /error and status codes such as
/// 404 or 429 at /error/404. No technical detail is ever shown (OWASP: information leakage).
/// </summary>
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ErrorModel : PageModel
{
    public int Code { get; private set; } = 500;

    public void OnGet(int? code) => Code = code ?? 500;

    // A failed form post (for example, one that hit the rate limit) is re-run here as a POST.
    public void OnPost(int? code) => OnGet(code);
}
