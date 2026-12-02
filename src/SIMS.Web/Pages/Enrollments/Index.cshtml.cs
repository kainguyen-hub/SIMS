using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application;

namespace SIMS.Web.Pages.Enrollments;
[Authorize(Policy = "LecturerOrAdmin")]
public sealed class IndexModel(IEnrollmentRepository enrollments, IStudentRepository students, ICourseRepository courses) : PageModel
{
 public const int PageSize = 20;
 [BindProperty] public int StudentId { get; set; }
 [BindProperty] public int CourseId { get; set; }
 public SelectList StudentOptions { get; private set; } = null!;
 public SelectList CourseOptions { get; private set; } = null!;
 public IReadOnlyList<EnrollmentDto> CurrentEnrollments { get; private set; } = [];
 public int PageNumber { get; private set; } = 1;
 public string? SuccessMessage { get; private set; }

 public async Task OnGetAsync(int page = 1, CancellationToken ct = default) { PageNumber = Math.Max(page, 1); await LoadAsync(ct); SuccessMessage = TempData["SuccessMessage"] as string; }
 public async Task<IActionResult> OnPostAsync(CancellationToken ct) { var result = await enrollments.EnrollAsync(StudentId, CourseId, ct); if (!result.Succeeded) ModelState.AddModelError(string.Empty, $"{result.Error!.Code}: {result.Error.Message}"); else TempData["SuccessMessage"] = "Student enrolled successfully."; if (result.Succeeded) return RedirectToPage(); await LoadAsync(ct); return Page(); }
 public async Task<IActionResult> OnPostUnenrollAsync(int enrollmentId, int page = 1, CancellationToken ct = default) { var result = await enrollments.RemoveAsync(enrollmentId, ct); if (!result.Succeeded) TempData["ErrorMessage"] = $"{result.Error!.Code}: {result.Error.Message}"; else TempData["SuccessMessage"] = "Enrollment removed successfully."; return RedirectToPage(new { page }); }
 private async Task LoadAsync(CancellationToken ct) { var studentList = await students.SearchAsync(null, null, 1, 100, ct); var courseList = await courses.SearchAsync(null, 1, 100, ct); StudentOptions = new SelectList(studentList.Select(x => new { x.StudentId, Label = $"{x.StudentCode} - {x.FirstName} {x.LastName}" }), "StudentId", "Label", StudentId); CourseOptions = new SelectList(courseList.Select(x => new { x.CourseId, Label = $"{x.CourseCode} - {x.CourseName}" }), "CourseId", "Label", CourseId); CurrentEnrollments = await enrollments.ListAsync(PageNumber, PageSize, ct); }
}
