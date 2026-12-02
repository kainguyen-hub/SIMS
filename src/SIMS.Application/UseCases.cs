using SIMS.Domain;

namespace SIMS.Application;

public sealed class StudentService(
    IStudentRepository students,
    IProgramRepository programs)
{
    public async Task<Result<StudentDto>> RegisterAsync(
        CreateStudentRequest request,
        CancellationToken cancellationToken)
    {
        var validation = StudentValidator.Validate(request);

        if (validation is not null)
        {
            return Result<StudentDto>.Failure(validation.Code, validation.Message);
        }

        if (!await programs.ExistsAsync(request.ProgramId, cancellationToken))
        {
            return Result<StudentDto>.Failure("PROGRAM_NOT_FOUND", "Program was not found.");
        }

        if (await students.ExistsCodeAsync(request.StudentCode, null, cancellationToken))
        {
            return Result<StudentDto>.Failure(
                "STUDENT_CODE_EXISTS",
                "Student code already exists.");
        }

        var student = new Student
        {
            StudentCode = request.StudentCode,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            DateOfBirth = request.DateOfBirth.Date,
            ProgramId = request.ProgramId
        };

        await students.AddAsync(student, cancellationToken);
        await students.SaveAsync(cancellationToken);

        return Result<StudentDto>.Success(
            (await students.GetAsync(student.StudentId, cancellationToken))!);
    }
}

public sealed class CourseService(
    ICourseRepository courses,
    IProgramRepository programs)
{
    public async Task<Result<CourseDto>> CreateAsync(
        CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CourseCode) ||
            string.IsNullOrWhiteSpace(request.CourseName))
        {
            return Result<CourseDto>.Failure("REQUIRED", "This field is required.");
        }

        if (request.Credits is < 1 or > 10)
        {
            return Result<CourseDto>.Failure(
                "INVALID_CREDITS",
                "Credits must be between 1 and 10.");
        }

        if (await courses.ExistsCodeAsync(request.CourseCode, null, cancellationToken))
        {
            return Result<CourseDto>.Failure(
                "COURSE_CODE_EXISTS",
                "Course code already exists.");
        }

        if (!await programs.ExistsAsync(request.ProgramId, cancellationToken))
        {
            return Result<CourseDto>.Failure("PROGRAM_NOT_FOUND", "Program was not found.");
        }

        var course = new Course
        {
            CourseCode = request.CourseCode,
            CourseName = request.CourseName,
            Credits = request.Credits,
            ProgramId = request.ProgramId,
            LecturerId = request.LecturerId
        };

        await courses.AddAsync(course, cancellationToken);
        await courses.SaveAsync(cancellationToken);

        return Result<CourseDto>.Success(
            (await courses.GetAsync(course.CourseId, cancellationToken))!);
    }
}
