using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class EnrollmentRepository(SimsDbContext db) : IEnrollmentRepository
{
    public async Task<Result> EnrollAsync(
        int studentId,
        int courseId,
        CancellationToken ct)
    {
        var course = await db.Courses
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.CourseId == courseId, ct);

        if (course is null)
        {
            return Result.Failure("COURSE_NOT_FOUND", "Course was not found.");
        }

        var programId = await db.Students
            .Where(x => x.StudentId == studentId)
            .Select(x => (int?)x.ProgramId)
            .SingleOrDefaultAsync(ct);

        if (programId is null)
        {
            return Result.Failure("STUDENT_NOT_FOUND", "Student was not found.");
        }

        if (programId != course.ProgramId)
        {
            return Result.Failure("COURSE_NOT_IN_PROGRAM", "Course does not belong to the student's program.");
        }

        if (await db.Enrollments.AnyAsync(x => x.StudentId == studentId && x.CourseId == courseId, ct))
        {
            return Result.Failure("ENROLLMENT_EXISTS", "The student is already enrolled in this course.");
        }

        db.Enrollments.Add(
            new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                EnrolledAt = DateTime.UtcNow
            });

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<IReadOnlyList<EnrollmentDto>> ListAsync(
        int page,
        int pageSize,
        CancellationToken ct) => await db.Enrollments
        .AsNoTracking()
        .OrderByDescending(x => x.EnrolledAt)
        .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100))
        .Take(Math.Clamp(pageSize, 1, 100))
        .Select(
            x => new EnrollmentDto(
                x.EnrollmentId,
                x.StudentId,
                x.Student.StudentCode,
                x.Student.FirstName + " " + x.Student.LastName,
                x.CourseId,
                x.Course.CourseCode,
                x.Course.CourseName,
                x.Course.Credits,
                x.Course.Lecturer == null
                    ? null
                    : x.Course.Lecturer.FirstName + " " + x.Course.Lecturer.LastName,
                 x.EnrolledAt)
             { Grade = x.Grade })
        .ToListAsync(ct);

    public async Task<IReadOnlyList<EnrollmentDto>> ListByStudentAsync(
        int studentId,
        int page,
        int pageSize,
        CancellationToken ct) => await db.Enrollments
        .AsNoTracking()
        .Where(x => x.StudentId == studentId)
        .OrderByDescending(x => x.EnrolledAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(
            x => new EnrollmentDto(
                x.EnrollmentId,
                x.StudentId,
                x.Student.StudentCode,
                x.Student.FirstName + " " + x.Student.LastName,
                x.CourseId,
                x.Course.CourseCode,
                x.Course.CourseName,
                x.Course.Credits,
                x.Course.Lecturer == null
                    ? null
                    : x.Course.Lecturer.FirstName + " " + x.Course.Lecturer.LastName,
                 x.EnrolledAt)
             { Grade = x.Grade })
        .ToListAsync(ct);

    public Task<bool> HasForCourseAsync(int courseId, CancellationToken ct) =>
        db.Enrollments.AnyAsync(x => x.CourseId == courseId, ct);

    public async Task<Result> RemoveAsync(int id, CancellationToken ct)
    {
        var e = await db.Enrollments.FindAsync([id], ct);

        if (e is null)
        {
            return Result.Failure("ENROLLMENT_NOT_FOUND", "Enrollment was not found.");
        }

        db.Enrollments.Remove(e);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
