using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;
using SIMS.Application;

namespace SIMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration configuration)
    {
        services.AddDbContext<SimsDbContext>(o => o.UseSqlServer(connectionString));

        services.AddScoped<IProgramRepository, ProgramRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IGradingService, GradingService>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IDashboardQueryService, DashboardQueryService>();
        services.AddScoped<StudentService>();
        services.AddScoped<CourseService>();
        services.AddScoped<IPaymentService, PaymentService>();

        services.AddScoped<IPaymentStrategy, CashPaymentStrategy>();
        services.AddScoped<IPaymentStrategy, BankTransferPaymentStrategy>();
        services.AddScoped<IPaymentStrategy, MomoPaymentStrategy>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.Configure<ImportSettings>(configuration.GetSection("ImportSettings"));
        services.AddSingleton<IImportJobQueue, ImportJobQueue>();
        services.AddScoped<IImportJobService, ImportJobService>();
        services.AddHostedService<ImportWorker>();

        services.AddIdentity<ApplicationUser, IdentityRole>(o =>
        {
            o.Password.RequiredLength = 8;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<SimsDbContext>();

        return services;
    }
}
