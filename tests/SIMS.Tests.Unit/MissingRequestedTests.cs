using Moq;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Tests.Unit;

public sealed class MissingRequestedTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task TC001_RegisterStudent_ValidData_SucceedsAndAddsStudentOnce()
    {
        var students = new Mock<IStudentRepository>();
        var programs = new Mock<IProgramRepository>();
        programs.Setup(x => x.ExistsAsync(1, Ct)).ReturnsAsync(true);
        students.Setup(x => x.ExistsCodeAsync("S001", null, Ct)).ReturnsAsync(false);
        students.Setup(x => x.GetAsync(It.IsAny<int>(), Ct)).ReturnsAsync(new StudentDto(1, "S001", "John", "Smith", "john@example.com", new DateTime(2000, 1, 1), 1, "IT", "Information Technology"));

        var result = await new StudentService(students.Object, programs.Object).RegisterAsync(new CreateStudentRequest("S001", "John", "Smith", "john@example.com", new DateTime(2000, 1, 1), 1), Ct);

        Assert.True(result.Succeeded);
        students.Verify(x => x.AddAsync(It.Is<Student>(s => s.StudentCode == "S001"), Ct), Times.Once);
    }

    [Fact]
    public async Task TC002_RegisterStudent_EmptyFirstName_ReturnsRequiredMessage()
    {
        var result = await NewStudentService().RegisterAsync(new CreateStudentRequest("S001", string.Empty, "Smith", string.Empty, new DateTime(2000, 1, 1), 1), Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("This field is required.", result.Error?.Message);
    }

    [Fact]
    public async Task TC003_RegisterStudent_InvalidFirstName_ReturnsInvalidNameMessage()
    {
        var result = await NewStudentService().RegisterAsync(new CreateStudentRequest("S001", "John@", "Smith", string.Empty, new DateTime(2000, 1, 1), 1), Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("Name may contain letters and spaces only.", result.Error?.Message);
    }

    [Fact]
    public async Task TC004_RegisterStudent_ExistingStudentCode_ReturnsDuplicateCode()
    {
        var students = new Mock<IStudentRepository>();
        var programs = new Mock<IProgramRepository>();
        programs.Setup(x => x.ExistsAsync(1, Ct)).ReturnsAsync(true);
        students.Setup(x => x.ExistsCodeAsync("S001", null, Ct)).ReturnsAsync(true);

        var result = await new StudentService(students.Object, programs.Object).RegisterAsync(new CreateStudentRequest("S001", "John", "Smith", string.Empty, new DateTime(2000, 1, 1), 1), Ct);

        Assert.False(result.Succeeded);
        Assert.Equal("STUDENT_CODE_EXISTS", result.Error?.Code);
    }

    [Fact]
    public async Task TC012_CreateCourse_ValidData_Succeeds()
    {
        var courses = new Mock<ICourseRepository>();
        var programs = new Mock<IProgramRepository>();
        programs.Setup(x => x.ExistsAsync(1, Ct)).ReturnsAsync(true);
        courses.Setup(x => x.ExistsCodeAsync("C001", null, Ct)).ReturnsAsync(false);
        courses.Setup(x => x.GetAsync(It.IsAny<int>(), Ct)).ReturnsAsync(new CourseDto(1, "C001", "Mathematics", 3, 1, "IT", null, null));

        var result = await new CourseService(courses.Object, programs.Object).CreateAsync(new CreateCourseRequest("C001", "Mathematics", 3, 1, null), Ct);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task TC013_CreateCourse_EmptyCourseName_ReturnsRequiredMessage()
    {
        var result = await new CourseService(new Mock<ICourseRepository>().Object, new Mock<IProgramRepository>().Object).CreateAsync(new CreateCourseRequest("C001", string.Empty, 3, 1, null), Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("This field is required.", result.Error?.Message);
    }

    private static StudentService NewStudentService() => new(new Mock<IStudentRepository>().Object, new Mock<IProgramRepository>().Object);
}
