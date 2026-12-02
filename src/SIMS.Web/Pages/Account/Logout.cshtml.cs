using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Infrastructure;

namespace SIMS.Web.Pages.Account;
public sealed class LogoutModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    public async Task<IActionResult> OnPostAsync() { await signInManager.SignOutAsync(); return RedirectToPage("/Account/Logout"); }
}
