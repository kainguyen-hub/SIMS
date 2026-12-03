using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class GradingService(SimsDbContext db) : IGradingService
{
    public async Task<Result> SetEnrollmentGradeAsync(
        string userId,
        bool isAdmin,
        int enrollmentId,
        decimal grade,
        CancellationToken cancellationToken)
    {
        if (grade < 0m || grade > 10m || decimal.Round(grade, 2) != grade)
        {
            return Result.Failure("INVALID_GRADE", "Grade must be between 0 and 10 with at most two decimal places.");
        }

        var enrollment = await db.Enrollments
            .Include(x => x.Course)
            .ThenInclude(x => x.Lecturer)
            .SingleOrDefaultAsync(x => x.EnrollmentId == enrollmentId, cancellationToken);

        if (enrollment is null)
        {
            return Result.Failure("ENROLLMENT_NOT_FOUND", "Enrollment was not found.");
        }

        if (!isAdmin && enrollment.Course.Lecturer?.ApplicationUserId != userId)
        {
            return Result.Failure("NOT_COURSE_LECTURER", "You are not the lecturer for this course.");
        }

        enrollment.Grade = grade;
        enrollment.GradedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<GradeDto>> ListGradesForCourseAsync(
        string userId,
        bool isAdmin,
        int courseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        return await db.Enrollments
            .AsNoTracking()
            .Where(x => x.CourseId == courseId && (isAdmin || (x.Course.Lecturer != null && x.Course.Lecturer.ApplicationUserId == userId)))
            .OrderBy(x => x.Student.StudentCode)
            .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100))
            .Take(Math.Clamp(pageSize, 1, 100))
            .Select(x => new GradeDto(
                x.EnrollmentId,
                x.Student.StudentCode,
                x.Student.FirstName + " " + x.Student.LastName,
                x.Grade))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseDto>> ListGradableCoursesAsync(
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        return await db.Courses
            .AsNoTracking()
            .Where(x => isAdmin || (x.Lecturer != null && x.Lecturer.ApplicationUserId == userId))
            .OrderBy(x => x.CourseCode)
            .Select(x => new CourseDto(
                x.CourseId,
                x.CourseCode,
                x.CourseName,
                x.Credits,
                x.ProgramId,
                x.Program.ProgramCode,
                x.LecturerId,
                x.Lecturer == null ? null : x.Lecturer.FirstName + " " + x.Lecturer.LastName))
            .ToListAsync(cancellationToken);
    }
}
