using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.MyCourses;

[Authorize(Policy = "StudentOnly")]
public sealed class IndexModel(IStudentRepository students, IEnrollmentRepository enrollments) : PageModel
{
    public const int PageSize = 20;
    public IReadOnlyList<EnrollmentDto> Courses { get; private set; } = [];
    public int PageNumber { get; private set; } = 1;

    public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        PageNumber = Math.Max(page, 1);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var studentId = userId is null ? null : await students.GetIdByApplicationUserIdAsync(userId, cancellationToken);
        if (studentId.HasValue) Courses = await enrollments.ListByStudentAsync(studentId.Value, PageNumber, PageSize, cancellationToken);
    }
}
