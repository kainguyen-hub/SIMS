using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application;

namespace SIMS.Web.Pages.Students;
[Authorize(Policy = "AdminOnly")]
public sealed class CreateModel(StudentService service, IProgramRepository programs) : PageModel
{
    [BindProperty] public CreateStudentRequest Input { get; set; } = new(string.Empty, string.Empty, string.Empty, string.Empty, DateTime.Today, 0);
    public SelectList Programs { get; private set; } = null!;
    public async Task OnGetAsync(CancellationToken ct) => await LoadProgramsAsync(ct);
    public async Task<IActionResult> OnPostAsync(CancellationToken ct) { var result = await service.RegisterAsync(Input, ct); if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Error!.Message); await LoadProgramsAsync(ct); return Page(); } return RedirectToPage("/Students/Details", new { id = result.Value!.StudentId }); }
    private async Task LoadProgramsAsync(CancellationToken ct) { Programs = new SelectList(await programs.ListAsync(ct), nameof(ProgramDto.ProgramId), nameof(ProgramDto.ProgramName)); }
}
