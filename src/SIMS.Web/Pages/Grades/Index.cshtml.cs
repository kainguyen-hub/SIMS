using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Grades;

[Authorize(Policy = "LecturerOrAdmin")]
public sealed class IndexModel(IGradingService grading) : PageModel
{
    public IReadOnlyList<CourseDto> Courses { get; private set; } = [];
    public IReadOnlyList<GradeDto> Grades { get; private set; } = [];
    public int CourseId { get; set; }
    public int PageNumber { get; private set; } = 1;
    public int? SavedEnrollmentId { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync(int? courseId, int page = 1, CancellationToken cancellationToken = default)
    {
        CourseId = courseId ?? 0;
        PageNumber = Math.Max(page, 1);
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostSaveGradeAsync(
        int enrollmentId,
        decimal grade,
        int courseId,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        var result = await grading.SetEnrollmentGradeAsync(
            userId,
            User.IsInRole("Admin"),
            enrollmentId,
            grade,
            cancellationToken);

        CourseId = courseId;
        PageNumber = Math.Max(page, 1);
        SavedEnrollmentId = result.Succeeded ? enrollmentId : null;
        ErrorMessage = result.Error is null ? null : $"{result.Error.Code}: {result.Error.Message}";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return;
        }

        Courses = await grading.ListGradableCoursesAsync(
            userId,
            User.IsInRole("Admin"),
            cancellationToken);

        if (CourseId > 0)
        {
            Grades = await grading.ListGradesForCourseAsync(
                userId,
                User.IsInRole("Admin"),
                CourseId,
                PageNumber,
                Paging.DefaultPageSize,
                cancellationToken);
        }
    }
}
