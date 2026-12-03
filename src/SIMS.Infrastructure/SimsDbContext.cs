using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class SimsDbContext(DbContextOptions<SimsDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Program> Programs => Set<Program>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Lecturer> Lecturers => Set<Lecturer>();
    public DbSet<AdminProfile> AdminProfiles => Set<AdminProfile>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AnnouncementChannel> AnnouncementChannels => Set<AnnouncementChannel>();
    public DbSet<ChannelSubscription> ChannelSubscriptions => Set<ChannelSubscription>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<ImportError> ImportErrors => Set<ImportError>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Program>(b => { b.HasKey(x => x.ProgramId); b.Property(x => x.ProgramCode).HasMaxLength(20).IsRequired(); b.HasIndex(x => x.ProgramCode).IsUnique(); b.Property(x => x.ProgramName).HasMaxLength(200).IsRequired(); b.Property(x => x.TuitionFeePerCredit).HasPrecision(18, 2); });
        modelBuilder.Entity<Student>(b => { b.HasKey(x => x.StudentId); b.Property(x => x.StudentCode).HasMaxLength(20).IsRequired(); b.HasIndex(x => x.StudentCode).IsUnique(); b.Property(x => x.Email).HasMaxLength(256); b.HasOne(x => x.Program).WithMany(x => x.Students).HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict); b.HasIndex(x => x.ApplicationUserId).IsUnique().HasFilter("[ApplicationUserId] IS NOT NULL"); b.Property(x => x.DateOfBirth).HasColumnType("date"); });
        modelBuilder.Entity<Lecturer>(b => { b.HasKey(x => x.LecturerId); b.HasIndex(x => x.StaffNumber).IsUnique(); b.Property(x => x.StaffNumber).HasMaxLength(20).IsRequired(); b.Property(x => x.Email).HasMaxLength(256); b.HasIndex(x => x.ApplicationUserId).IsUnique().HasFilter("[ApplicationUserId] IS NOT NULL"); });
        modelBuilder.Entity<AdminProfile>(b => { b.HasKey(x => x.AdminProfileId); b.HasIndex(x => x.StaffNumber).IsUnique(); b.HasIndex(x => x.ApplicationUserId).IsUnique(); });
        modelBuilder.Entity<Course>(b => { b.HasKey(x => x.CourseId); b.HasIndex(x => x.CourseCode).IsUnique(); b.Property(x => x.CourseCode).HasMaxLength(20).IsRequired(); b.Property(x => x.CourseName).HasMaxLength(200).IsRequired(); b.HasOne(x => x.Program).WithMany(x => x.Courses).HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict); b.HasOne(x => x.Lecturer).WithMany(x => x.Courses).HasForeignKey(x => x.LecturerId).OnDelete(DeleteBehavior.SetNull); });
        modelBuilder.Entity<Enrollment>(b => { b.HasKey(x => x.EnrollmentId); b.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique(); b.Property(x => x.Grade).HasPrecision(4, 2); b.Property(x => x.GradedAt).HasColumnType("datetime2"); b.HasOne(x => x.Student).WithMany(x => x.Enrollments).HasForeignKey(x => x.StudentId); b.HasOne(x => x.Course).WithMany(x => x.Enrollments).HasForeignKey(x => x.CourseId); });
        modelBuilder.Entity<Payment>(b => { b.HasKey(x => x.PaymentId); b.Property(x => x.Amount).HasPrecision(18, 2); b.Property(x => x.Method).HasConversion<string>(); b.Property(x => x.Status).HasConversion<string>(); b.Property(x => x.Message).HasMaxLength(500); });
        modelBuilder.Entity<AnnouncementChannel>(b => { b.HasKey(x => x.ChannelId); b.HasIndex(x => x.Name).IsUnique(); b.Property(x => x.Name).HasMaxLength(50).IsRequired(); });
        modelBuilder.Entity<ChannelSubscription>(b => { b.HasKey(x => x.SubscriptionId); b.HasIndex(x => new { x.ApplicationUserId, x.ChannelId }).IsUnique(); });
        modelBuilder.Entity<Announcement>(b => { b.HasKey(x => x.AnnouncementId); b.Property(x => x.Title).HasMaxLength(200).IsRequired(); b.Property(x => x.Body).HasMaxLength(4000).IsRequired(); });
        modelBuilder.Entity<Notification>(b => { b.HasKey(x => x.NotificationId); b.HasIndex(x => new { x.RecipientUserId, x.IsRead }); });
        modelBuilder.Entity<ImportJob>(b => { b.HasKey(x => x.JobId); b.Property(x => x.Status).HasConversion<string>(); b.Property(x => x.FileName).HasMaxLength(260).IsRequired(); b.Property(x => x.ErrorMessage).HasMaxLength(1000); });
        modelBuilder.Entity<ImportError>(b => { b.HasKey(x => x.ErrorId); b.HasIndex(x => x.JobId); b.Property(x => x.ErrorCode).HasMaxLength(50).IsRequired(); b.Property(x => x.ErrorMessage).HasMaxLength(500).IsRequired(); b.HasOne(x => x.Job).WithMany(x => x.Errors).HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade); });
    }
}
