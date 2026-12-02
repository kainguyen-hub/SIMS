using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Infrastructure;

namespace SIMS.Web.Pages.Account;

public sealed class LoginModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    [BindProperty, Required, EmailAddress, Display(Name = "Email")] public string Email { get; set; } = string.Empty;
    [BindProperty, Required, DataType(DataType.Password), Display(Name = "Mật khẩu")] public string Password { get; set; } = string.Empty;
    public void OnGet(string? returnUrl = null) => ReturnUrl = returnUrl;
    public string? ReturnUrl { get; private set; }
    public async Task<IActionResult> OnPostAsync(string? returnUrl, CancellationToken ct)
    {
        if (!ModelState.IsValid) return Page();
        var result = await signInManager.PasswordSignInAsync(Email, Password, false, true);
        if (result.Succeeded) return LocalRedirect(returnUrl ?? "/");
        ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng."); return Page();
    }
}
