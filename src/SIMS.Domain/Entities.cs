namespace SIMS.Domain;

public sealed class Program
{
    public int ProgramId { get; set; }
    public string ProgramCode { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public decimal TuitionFeePerCredit { get; set; }
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public sealed class Student
{
    public int StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public int ProgramId { get; set; }
    public Program Program { get; set; } = null!;
    public string? ApplicationUserId { get; set; }
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public sealed class Lecturer
{
    public int LecturerId { get; set; }
    public string StaffNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ApplicationUserId { get; set; }
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public sealed class AdminProfile
{
    public int AdminProfileId { get; set; }
    public string StaffNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string ApplicationUserId { get; set; } = string.Empty;
}

public sealed class Course
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int ProgramId { get; set; }
    public Program Program { get; set; } = null!;
    public int? LecturerId { get; set; }
    public Lecturer? Lecturer { get; set; }
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

public sealed class Enrollment
{
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime EnrolledAt { get; set; }
    public decimal? Grade { get; set; }
    public DateTime? GradedAt { get; set; }
}

public sealed class Payment
{
    public int PaymentId { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? ProviderReference { get; set; }
    public string Message { get; set; } = string.Empty;
    public string RecordedByUserId { get; set; } = string.Empty;
}

public sealed class AnnouncementChannel
{
    public int ChannelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<ChannelSubscription> Subscriptions { get; set; } = new List<ChannelSubscription>();
    public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
}

public sealed class ChannelSubscription
{
    public int SubscriptionId { get; set; }
    public string ApplicationUserId { get; set; } = string.Empty;
    public int ChannelId { get; set; }
    public AnnouncementChannel Channel { get; set; } = null!;
}

public sealed class Announcement
{
    public int AnnouncementId { get; set; }
    public int ChannelId { get; set; }
    public AnnouncementChannel Channel { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}

public sealed class Notification
{
    public int NotificationId { get; set; }
    public string RecipientUserId { get; set; } = string.Empty;
    public int AnnouncementId { get; set; }
    public Announcement Announcement { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

public sealed class ImportJob
{
    public Guid JobId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public ImportJobStatus Status { get; set; }
    public int TotalRows { get; set; }
    public int SuccessRows { get; set; }
    public int FailedRows { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public ICollection<ImportError> Errors { get; set; } = new List<ImportError>();
}

public sealed class ImportError
{
    public int ErrorId { get; set; }
    public Guid JobId { get; set; }
    public ImportJob Job { get; set; } = null!;
    public int RowNumber { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}
