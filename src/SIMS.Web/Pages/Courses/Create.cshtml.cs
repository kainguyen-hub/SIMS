using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application;

namespace SIMS.Web.Pages.Courses;
[Authorize(Policy = "AdminOnly")]
public sealed class CreateModel(CourseService service, IProgramRepository programs) : PageModel
{
 [BindProperty] public CreateCourseRequest Input { get; set; } = new(string.Empty, string.Empty, 1, 0, null); public SelectList Programs { get; private set; } = null!;
 public async Task OnGetAsync(CancellationToken ct) => await LoadAsync(ct);
 public async Task<IActionResult> OnPostAsync(CancellationToken ct) { var result = await service.CreateAsync(Input, ct); if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Error!.Message); await LoadAsync(ct); return Page(); } return RedirectToPage("/Courses/Details", new { id = result.Value!.CourseId }); }
 private async Task LoadAsync(CancellationToken ct) => Programs = new SelectList(await programs.ListAsync(ct), nameof(ProgramDto.ProgramId), nameof(ProgramDto.ProgramName));
}
