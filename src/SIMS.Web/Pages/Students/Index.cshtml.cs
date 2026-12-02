using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Students;
[Authorize(Policy = "LecturerOrAdmin")]
public sealed class IndexModel(IStudentRepository students) : PageModel
{
    public IReadOnlyList<StudentDto> Students { get; private set; } = [];
    public string? Search { get; set; }
    public async Task OnGetAsync(string? search, int page = 1, CancellationToken ct = default) { Search = search; Students = await students.SearchAsync(search, null, page, Paging.DefaultPageSize, ct); }
}
