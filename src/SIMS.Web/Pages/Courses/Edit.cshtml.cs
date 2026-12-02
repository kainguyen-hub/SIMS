using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Courses;
[Authorize(Policy = "AdminOnly")]
public sealed class EditModel(ICourseRepository courses) : PageModel
{
 [BindProperty] public int Id { get; set; } [BindProperty] public EditInput Input { get; set; } = new();
 public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct) { var course = await courses.GetAsync(id, ct); if (course is null) return NotFound(); Id = id; Input = new EditInput { CourseName = course.CourseName, Credits = course.Credits }; return Page(); }
 public async Task<IActionResult> OnPostAsync(CancellationToken ct) { var course = await courses.GetAsync(Id, ct); if (course is null) return NotFound(); ModelState.AddModelError(string.Empty, "Course editing requires the complete update use case."); return Page(); }
 public sealed class EditInput { public string CourseName { get; set; } = string.Empty; public int Credits { get; set; } }
}
