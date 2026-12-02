using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class DashboardQueryService(
    SimsDbContext db,
    IStudentRepository students) : IDashboardQueryService
{
    public async Task<DashboardDto> GetAsync(
        string userId,
        UserRole role,
        CancellationToken ct)
    {
        var totals = new DashboardDto(
            await db.Students.CountAsync(ct),
            await db.Courses.CountAsync(ct),
            await db.ImportJobs.CountAsync(
                x => x.Status == ImportJobStatus.Pending ||
                     x.Status == ImportJobStatus.Processing,
                ct),
            0,
            0,
            0,
            0);

        if (role == UserRole.Student)
        {
            var studentId = await students.GetIdByApplicationUserIdAsync(userId, ct) ?? 0;
            var balance = await db.Students
                .Where(s => s.StudentId == studentId)
                .Select(
                    s => s.Enrollments.Sum(
                        e => (decimal)e.Course.Credits * e.Course.Program.TuitionFeePerCredit)
                        - (s.Payments
                            .Where(p => p.Status == PaymentStatus.Succeeded)
                            .Sum(p => (decimal?)p.Amount) ?? 0m))
                .SingleOrDefaultAsync(ct);

            return totals with
            {
                StudentCourses = await db.Enrollments.CountAsync(
                    x => x.StudentId == studentId,
                    ct),
                OutstandingBalance = balance
            };
        }

        if (role == UserRole.Lecturer)
        {
            var lecturerId = await db.Lecturers
                .Where(x => x.ApplicationUserId == userId)
                .Select(x => (int?)x.LecturerId)
                .SingleOrDefaultAsync(ct) ?? 0;
            var courseIds = db.Courses
                .Where(x => x.LecturerId == lecturerId)
                .Select(x => x.CourseId);

            return totals with
            {
                LecturerCourses = await courseIds.CountAsync(ct),
                LecturerStudents = await db.Enrollments
                    .Where(x => courseIds.Contains(x.CourseId))
                    .Select(x => x.StudentId)
                    .Distinct()
                    .CountAsync(ct)
            };
        }

        return totals;
    }
}
