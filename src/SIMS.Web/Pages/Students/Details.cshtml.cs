using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application;

namespace SIMS.Web.Pages.Students;
[Authorize(Policy = "LecturerOrAdmin")]
public sealed class DetailsModel(IStudentRepository students) : PageModel
{
    public StudentDto? Student { get; private set; }
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (User.IsInRole("Lecturer"))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            if (!await students.CanLecturerAccessAsync(id, userId, ct)) return Forbid();
        }
        Student = await students.GetAsync(id, ct);
        return Page();
    }
}
