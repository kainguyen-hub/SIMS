using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Courses;
[Authorize(Policy = "LecturerOrAdmin")]
public sealed class IndexModel(ICourseRepository courses) : PageModel
{
    public IReadOnlyList<CourseDto> Courses { get; private set; } = [];
    public string? Search { get; set; }
    public async Task OnGetAsync(string? search, int page = 1, CancellationToken ct = default) { Search = search; Courses = await courses.SearchAsync(search, page, Paging.DefaultPageSize, ct); }
}
