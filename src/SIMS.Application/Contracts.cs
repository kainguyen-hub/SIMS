using SIMS.Domain;

namespace SIMS.Application;

public sealed record StudentDto(int StudentId, string StudentCode, string FirstName, string LastName, string Email, DateTime DateOfBirth, int ProgramId, string ProgramCode, string ProgramName);
public sealed record CourseDto(int CourseId, string CourseCode, string CourseName, int Credits, int ProgramId, string ProgramCode, int? LecturerId, string? LecturerName);
public sealed record ProgramDto(int ProgramId, string ProgramCode, string ProgramName, decimal TuitionFeePerCredit);
public sealed record PaymentDto(int PaymentId, int StudentId, decimal Amount, PaymentMethod Method, PaymentStatus Status, DateTime? PaidAt, string Message);
public sealed record EnrollmentDto(int EnrollmentId, int StudentId, string StudentCode, string StudentName, int CourseId, string CourseCode, string CourseName, int Credits, string? LecturerName, DateTime EnrolledAt)
{
    public decimal? Grade { get; init; }
}
public sealed record GradeDto(int EnrollmentId, string StudentCode, string StudentName, decimal? Grade);
public sealed record NotificationDto(int NotificationId, string Title, string Body, DateTime CreatedAt, bool IsRead);
public sealed record ImportJobDto(Guid JobId, string FileName, ImportJobStatus Status, int TotalRows, int SuccessRows, int FailedRows, DateTime CreatedAt, DateTime? FinishedAt, string? ErrorMessage);
public sealed record ImportErrorDto(int RowNumber, string ErrorCode, string ErrorMessage);
public sealed record DashboardDto(int TotalStudents, int TotalCourses, int RunningImports, int LecturerCourses, int LecturerStudents, int StudentCourses, decimal OutstandingBalance);
public sealed record PaymentRequest(int StudentId, decimal Amount, PaymentMethod Method, string RecordedByUserId);
public sealed record PaymentResult(PaymentStatus Status, string ProviderReference, string ServiceName);
public sealed record CreateStudentRequest(string StudentCode, string FirstName, string LastName, string Email, DateTime DateOfBirth, int ProgramId);
public sealed record CreateCourseRequest(string CourseCode, string CourseName, int Credits, int ProgramId, int? LecturerId);
public sealed record AnnouncementDto(int AnnouncementId, string Title, string Body, string ChannelName, DateTime CreatedAt, string CreatedByUserId);
public sealed record AnnouncementChannelDto(int ChannelId, string Name, bool IsSubscribed);
public sealed record CreateAccountRequest(string Email, string Password, UserRole Role, string FirstName, string LastName, string StaffNumber, int? StudentId);
public sealed record AccountDto(string Email, string Role, string LinkedRecord, DateTime? CreatedAt);

public interface IStudentRepository
{
    Task<StudentDto?> GetAsync(int id, CancellationToken cancellationToken);
    Task<int?> GetIdByApplicationUserIdAsync(string applicationUserId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentDto>> SearchAsync(string? search, int? programId, int page, int pageSize, CancellationToken cancellationToken);
    Task<bool> ExistsCodeAsync(string code, int? excludingId, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    Task<bool> CanLecturerAccessAsync(int studentId, string applicationUserId, CancellationToken cancellationToken);
    Task AddAsync(Student student, CancellationToken cancellationToken);
    Task SaveAsync(CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
public interface IImportJobQueue
{
    ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken);
    ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken);
}
public interface IProgramRepository { Task<IReadOnlyList<ProgramDto>> ListAsync(CancellationToken cancellationToken); Task<bool> ExistsAsync(int id, CancellationToken cancellationToken); }
public interface ICourseRepository
{
    Task<CourseDto?> GetAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<CourseDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<bool> ExistsCodeAsync(string code, int? excludingId, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    Task AddAsync(Course course, CancellationToken cancellationToken);
    Task SaveAsync(CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
public interface IEnrollmentRepository { Task<Result> EnrollAsync(int studentId, int courseId, CancellationToken cancellationToken); Task<IReadOnlyList<EnrollmentDto>> ListAsync(int page, int pageSize, CancellationToken cancellationToken); Task<IReadOnlyList<EnrollmentDto>> ListByStudentAsync(int studentId, int page, int pageSize, CancellationToken cancellationToken); Task<bool> HasForCourseAsync(int courseId, CancellationToken cancellationToken); Task<Result> RemoveAsync(int id, CancellationToken cancellationToken); }
public interface IGradingService
{
    Task<Result> SetEnrollmentGradeAsync(string userId, bool isAdmin, int enrollmentId, decimal grade, CancellationToken cancellationToken);
    Task<IReadOnlyList<GradeDto>> ListGradesForCourseAsync(string userId, bool isAdmin, int courseId, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<CourseDto>> ListGradableCoursesAsync(string userId, bool isAdmin, CancellationToken cancellationToken);
}
public interface IPaymentRepository { Task<decimal> GetBalanceAsync(int studentId, CancellationToken cancellationToken); Task AddAsync(Payment payment, CancellationToken cancellationToken); Task SaveAsync(CancellationToken cancellationToken); Task<IReadOnlyList<PaymentDto>> ListAsync(int? studentId, int page, int pageSize, CancellationToken cancellationToken); }
public interface IPaymentStrategy { PaymentMethod Method { get; } Task<PaymentResult> PayAsync(PaymentRequest request, CancellationToken cancellationToken); }
public interface IPaymentService { Task<Result<PaymentDto>> PayAsync(PaymentRequest request, CancellationToken cancellationToken); }
public interface IAnnouncementService
{
    Task<Result> PublishAsync(int channelId, string title, string body, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnnouncementDto>> ListAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnnouncementChannelDto>> ListChannelsAsync(string userId, CancellationToken cancellationToken);
    Task<Result> SubscribeAsync(int channelId, string userId, CancellationToken cancellationToken);
    Task<Result> UnsubscribeAsync(int channelId, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<NotificationDto>> ListNotificationsAsync(string userId, int page, int pageSize, CancellationToken cancellationToken);
    Task<Result> MarkReadAsync(int notificationId, string userId, CancellationToken cancellationToken);
}
public interface INotificationRepository { Task<IReadOnlyList<NotificationDto>> ListAsync(string userId, int page, int pageSize, CancellationToken cancellationToken); Task MarkReadAsync(int id, string userId, CancellationToken cancellationToken); Task<int> CountUnreadAsync(string userId, CancellationToken cancellationToken); }
public interface IDashboardQueryService { Task<DashboardDto> GetAsync(string userId, UserRole role, CancellationToken cancellationToken); }
public interface IAccountService
{
    Task<Result> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentDto>> ListStudentsWithoutAccountAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AccountDto>> ListAsync(int page, int pageSize, CancellationToken cancellationToken);
}
public interface IImportJobService
{
    Task<Result<ImportJobDto>> CreateAsync(string fileName, Stream content, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ImportJobDto>> ListAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<ImportJobDto?> GetAsync(Guid jobId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ImportErrorDto>> ListErrorsAsync(Guid jobId, int page, int pageSize, CancellationToken cancellationToken);
    Task<Result> CancelAsync(Guid jobId, CancellationToken cancellationToken);
}
