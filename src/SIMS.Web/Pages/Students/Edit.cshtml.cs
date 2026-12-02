using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Students;
[Authorize(Policy = "AdminOnly")]
public sealed class EditModel(IStudentRepository students) : PageModel
{
    [BindProperty] public int Id { get; set; }
    [BindProperty] public EditInput Input { get; set; } = new();
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct) { var student = await students.GetAsync(id, ct); if (student is null) return NotFound(); Id = id; Input = new EditInput { FirstName = student.FirstName, LastName = student.LastName, Email = student.Email }; return Page(); }
    public async Task<IActionResult> OnPostAsync(CancellationToken ct) { var student = await students.GetAsync(Id, ct); if (student is null) return NotFound(); ModelState.AddModelError(string.Empty, "Student editing requires the complete update use case."); return Page(); }
    public sealed class EditInput { public string FirstName { get; set; } = string.Empty; public string LastName { get; set; } = string.Empty; public string Email { get; set; } = string.Empty; }
}
