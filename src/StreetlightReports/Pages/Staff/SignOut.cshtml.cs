using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace StreetlightReports.Pages.Staff;

/// <summary>
/// Signing out only happens on POST (with an anti-forgery token). If a plain link could sign
/// people out, any other website could do it to them with an image tag (a CSRF attack).
/// </summary>
public class SignOutModel(SignInManager<IdentityUser> signInManager) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Staff/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        TempData["Success"] = "You have signed out.";
        return RedirectToPage("/Staff/SignIn");
    }
}
