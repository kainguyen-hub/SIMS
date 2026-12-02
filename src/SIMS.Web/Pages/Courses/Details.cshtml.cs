using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Courses;
[Authorize(Policy = "LecturerOrAdmin")]
public sealed class DetailsModel(ICourseRepository courses) : PageModel
{
 public CourseDto? Course { get; private set; } public async Task OnGetAsync(int id, CancellationToken ct) => Course = await courses.GetAsync(id, ct);
}
