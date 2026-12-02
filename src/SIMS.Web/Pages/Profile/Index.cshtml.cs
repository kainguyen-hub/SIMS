using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SIMS.Web.Pages.Profile;
[Authorize]
public sealed class IndexModel : PageModel
{
 public string FirstName { get; set; } = string.Empty; public string LastName { get; set; } = string.Empty; public string Email { get; set; } = string.Empty; public void OnGet() => Email = User.Identity?.Name ?? string.Empty; public void OnPost() { }
}
