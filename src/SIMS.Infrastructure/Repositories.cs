using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class ProgramRepository(SimsDbContext db) : IProgramRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken ct) =>
        db.Programs.AnyAsync(x => x.ProgramId == id, ct);

    public async Task<IReadOnlyList<ProgramDto>> ListAsync(CancellationToken ct) =>
        await db.Programs
            .AsNoTracking()
            .OrderBy(x => x.ProgramCode)
            .Select(
                x => new ProgramDto(
                    x.ProgramId,
                    x.ProgramCode,
                    x.ProgramName,
                    x.TuitionFeePerCredit))
            .ToListAsync(ct);
}

public sealed class StudentRepository(SimsDbContext db) : IStudentRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken ct) =>
        db.Students.AnyAsync(x => x.StudentId == id, ct);

    public Task<bool> CanLecturerAccessAsync(
        int studentId,
        string applicationUserId,
        CancellationToken ct) =>
        db.Enrollments.AnyAsync(
            x => x.StudentId == studentId &&
                 x.Course.Lecturer != null &&
                 x.Course.Lecturer.ApplicationUserId == applicationUserId,
            ct);

    public Task<int?> GetIdByApplicationUserIdAsync(
        string applicationUserId,
        CancellationToken ct) =>
        db.Students
            .Where(x => x.ApplicationUserId == applicationUserId)
            .Select(x => (int?)x.StudentId)
            .SingleOrDefaultAsync(ct);

    public Task<bool> ExistsCodeAsync(
        string code,
        int? excludingId,
        CancellationToken ct) =>
        db.Students.AnyAsync(
            x => x.StudentCode == code &&
                 (!excludingId.HasValue || x.StudentId != excludingId.Value),
            ct);

    public async Task<StudentDto?> GetAsync(
        int id,
        CancellationToken ct) => await db.Students
        .AsNoTracking()
        .Where(x => x.StudentId == id)
        .Select(
            x => new StudentDto(
                x.StudentId,
                x.StudentCode,
                x.FirstName,
                x.LastName,
                x.Email,
                x.DateOfBirth,
                x.ProgramId,
                x.Program.ProgramCode,
                x.Program.ProgramName))
        .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<StudentDto>> SearchAsync(
        string? search,
        int? programId,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var q = db.Students
            .AsNoTracking()
            .Where(x => programId == null || x.ProgramId == programId)
            .Where(
                x => string.IsNullOrEmpty(search) ||
                     x.StudentCode.Contains(search!) ||
                     (x.FirstName + " " + x.LastName).Contains(search!));

        return await q
            .OrderBy(x => x.StudentCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(
                x => new StudentDto(
                    x.StudentId,
                    x.StudentCode,
                    x.FirstName,
                    x.LastName,
                    x.Email,
                    x.DateOfBirth,
                    x.ProgramId,
                    x.Program.ProgramCode,
                    x.Program.ProgramName))
            .ToListAsync(ct);
    }

    public Task AddAsync(Student student, CancellationToken ct) =>
        db.Students.AddAsync(student, ct).AsTask();

    public Task SaveAsync(CancellationToken ct) =>
        db.SaveChangesAsync(ct);

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var item = await db.Students.FindAsync([id], ct);

        if (item is not null)
        {
            db.Students.Remove(item);
        }
    }
}

public sealed class CourseRepository(SimsDbContext db) : ICourseRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken ct) =>
        db.Courses.AnyAsync(x => x.CourseId == id, ct);

    public Task<bool> ExistsCodeAsync(
        string code,
        int? excludingId,
        CancellationToken ct) =>
        db.Courses.AnyAsync(
            x => x.CourseCode == code &&
                 (!excludingId.HasValue || x.CourseId != excludingId),
            ct);

    public async Task<CourseDto?> GetAsync(
        int id,
        CancellationToken ct) => await db.Courses
        .AsNoTracking()
        .Where(x => x.CourseId == id)
        .Select(
            x => new CourseDto(
                x.CourseId,
                x.CourseCode,
                x.CourseName,
                x.Credits,
                x.ProgramId,
                x.Program.ProgramCode,
                x.LecturerId,
                x.Lecturer == null
                    ? null
                    : x.Lecturer.FirstName + " " + x.Lecturer.LastName))
        .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CourseDto>> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct) => await db.Courses
        .AsNoTracking()
        .Where(
            x => string.IsNullOrEmpty(search) ||
                 x.CourseCode.Contains(search!) ||
                 x.CourseName.Contains(search!))
        .OrderBy(x => x.CourseCode)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(
            x => new CourseDto(
                x.CourseId,
                x.CourseCode,
                x.CourseName,
                x.Credits,
                x.ProgramId,
                x.Program.ProgramCode,
                x.LecturerId,
                x.Lecturer == null
                    ? null
                    : x.Lecturer.FirstName + " " + x.Lecturer.LastName))
        .ToListAsync(ct);

    public Task AddAsync(Course course, CancellationToken ct) =>
        db.Courses.AddAsync(course, ct).AsTask();

    public Task SaveAsync(CancellationToken ct) =>
        db.SaveChangesAsync(ct);

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var item = await db.Courses.FindAsync([id], ct);

        if (item is not null)
        {
            db.Courses.Remove(item);
        }
    }
}
