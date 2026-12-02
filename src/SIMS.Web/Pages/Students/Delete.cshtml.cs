using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Students;
[Authorize(Policy = "AdminOnly")]
public sealed class DeleteModel(IStudentRepository students) : PageModel
{
    [BindProperty] public int Id { get; set; } public StudentDto? Student { get; private set; }
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct) { Id = id; Student = await students.GetAsync(id, ct); return Student is null ? NotFound() : Page(); }
    public async Task<IActionResult> OnPostAsync(CancellationToken ct) { await students.DeleteAsync(Id, ct); await students.SaveAsync(ct); return RedirectToPage("/Students/Index"); }
}
