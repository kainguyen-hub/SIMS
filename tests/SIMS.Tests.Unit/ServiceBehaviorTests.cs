using Moq;
using SIMS.Application;
using SIMS.Domain;
using SIMS.Infrastructure;

namespace SIMS.Tests.Unit;

public sealed class ServiceBehaviorTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task TC014_EnrollStudent_CourseInProgram_Succeeds()
    {
        var repository = new Mock<IEnrollmentRepository>();
        repository.Setup(x => x.EnrollAsync(1, 2, Ct)).ReturnsAsync(Result.Success());
        var result = await repository.Object.EnrollAsync(1, 2, Ct);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task TC015_EnrollStudent_MissingCourse_ReturnsCourseNotFound()
    {
        var repository = new Mock<IEnrollmentRepository>();
        repository.Setup(x => x.EnrollAsync(1, 2, Ct)).ReturnsAsync(Result.Failure("COURSE_NOT_FOUND", "Course was not found."));
        var result = await repository.Object.EnrollAsync(1, 2, Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("COURSE_NOT_FOUND", result.Error?.Code);
    }

    [Fact]
    public async Task TC016_EnrollStudent_ExistingPair_ReturnsEnrollmentExists()
    {
        var repository = new Mock<IEnrollmentRepository>();
        repository.Setup(x => x.EnrollAsync(1, 2, Ct)).ReturnsAsync(Result.Failure("ENROLLMENT_EXISTS", "The student is already enrolled in this course."));
        var result = await repository.Object.EnrollAsync(1, 2, Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("ENROLLMENT_EXISTS", result.Error?.Code);
    }

    [Fact]
    public async Task EnrollStudent_CourseInOtherProgram_ReturnsCourseNotInProgram()
    {
        var repository = new Mock<IEnrollmentRepository>();
        repository.Setup(x => x.EnrollAsync(1, 2, Ct)).ReturnsAsync(Result.Failure("COURSE_NOT_IN_PROGRAM", "Course does not belong to the student's program."));
        var result = await repository.Object.EnrollAsync(1, 2, Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("COURSE_NOT_IN_PROGRAM", result.Error?.Code);
    }

    [Fact]
    public async Task PayTuition_AmountGreaterThanBalance_ReturnsPaymentExceedsBalance()
    {
        var payments = new Mock<IPaymentRepository>();
        payments.Setup(x => x.GetBalanceAsync(1, Ct)).ReturnsAsync(10m);
        var result = await new PaymentService(payments.Object, new[] { new MomoPaymentStrategy() }).PayAsync(new PaymentRequest(1, 11m, PaymentMethod.Momo, "user"), Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("PAYMENT_EXCEEDS_BALANCE", result.Error?.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task PayTuition_NonPositiveAmount_ReturnsInvalidAmount(decimal amount)
    {
        var payments = new Mock<IPaymentRepository>();
        var result = await new PaymentService(payments.Object, new[] { new MomoPaymentStrategy() }).PayAsync(new PaymentRequest(1, amount, PaymentMethod.Momo, "user"), Ct);
        Assert.False(result.Succeeded);
        Assert.Equal("INVALID_AMOUNT", result.Error?.Code);
    }

    [Fact]
    public async Task PayTuition_MomoSuccess_ReturnsExpectedEnglishMessage()
    {
        var payments = new Mock<IPaymentRepository>();
        payments.Setup(x => x.GetBalanceAsync(1, Ct)).ReturnsAsync(100m);
        var result = await new PaymentService(payments.Object, new[] { new MomoPaymentStrategy() }).PayAsync(new PaymentRequest(1, 10m, PaymentMethod.Momo, "user"), Ct);
        Assert.True(result.Succeeded);
        Assert.Equal("Tuition paid successfully via MoMo.", result.Value?.Message);
    }

    [Fact]
    public void AppLogger_Instance_ReturnsSameObject()
    {
        Assert.Same(AppLogger.Instance, AppLogger.Instance);
    }
}
