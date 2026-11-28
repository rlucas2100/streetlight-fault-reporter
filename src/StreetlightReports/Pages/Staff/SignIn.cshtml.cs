using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using StreetlightReports.Infrastructure;

namespace StreetlightReports.Pages.Staff;

/// <summary>
/// Staff sign-in. There is deliberately no "register" page: staff accounts are created by
/// an administrator (here, by the seeder), never by members of the public.
/// </summary>
[EnableRateLimiting(RateLimiting.SignIn)]
public class SignInModel(SignInManager<IdentityUser> signInManager, ILogger<SignInModel> logger) : PageModel
{
    public static readonly IReadOnlyList<ErrorSummaryField> ErrorFields =
    [
        new("", "Input_Email"),
        new("Input.Email", "Input_Email"),
        new("Input.Password", "Input_Password"),
    ];

    [BindProperty(Name = "Input")]
    public SignInInput Input { get; set; } = new();

    /// <summary>Where to go after signing in. Only ever followed if it points to this site.</summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() =>
        signInManager.IsSignedIn(User) ? LocalRedirect(SafeReturnUrl) : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Laravel equivalent: Auth::attempt(). Identity checks the salted password hash and
        // counts failures so the account locks after 5 wrong attempts.
        var result = await signInManager.PasswordSignInAsync(
            Input.Email!, Input.Password!, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("Staff member {Email} signed in", Input.Email);
            return LocalRedirect(SafeReturnUrl);
        }

        // Security logging (OWASP A09): record failures, never the password itself.
        logger.LogWarning("Failed staff sign-in for {Email}. Locked out: {LockedOut}", Input.Email, result.IsLockedOut);

        // One message for every failure, so the page never reveals which email addresses
        // have accounts (user enumeration), while still explaining the lockout rule.
        ModelState.AddModelError(string.Empty,
            "Enter a correct email address and password. After 5 wrong attempts, sign in is paused for 15 minutes.");
        return Page();
    }

    /// <summary>
    /// Url.IsLocalUrl stops an "open redirect", where a link like
    /// /staff/sign-in?returnUrl=https://evil.example would send staff to another site.
    /// </summary>
    private string SafeReturnUrl => Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Page("/Staff/Index")!;
}

public sealed class SignInInput
{
    [Required(ErrorMessage = "Enter your email address")]
    [EmailAddress(ErrorMessage = "Enter an email address in the correct format, like name@example.org")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Enter your password")]
    public string? Password { get; set; }
}
