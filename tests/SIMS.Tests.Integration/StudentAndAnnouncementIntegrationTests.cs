using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application;
using SIMS.Domain;
using SIMS.Infrastructure;

namespace SIMS.Tests.Integration;

[Collection("SIMS integration")]
public sealed class StudentAndAnnouncementIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;
    private static readonly CancellationToken Ct = CancellationToken.None;

    public StudentAndAnnouncementIntegrationTests(CustomWebApplicationFactory factory) => this.factory = factory;

    [Fact]
    public async Task TC006_SearchByStudentCode_ReturnsOnlyMatchingStudent()
    {
        var suffix = Suffix();
        var programId = await CreateProgramAsync($"TC6{suffix}");
        var matchingCode = $"MATCH{suffix}";
        await CreateStudentAsync(matchingCode, programId);
        await CreateStudentAsync($"OTHER{suffix}", programId);

        using var scope = factory.Services.CreateScope();
        var students = scope.ServiceProvider.GetRequiredService<IStudentRepository>();
        var result = await students.SearchAsync(matchingCode, null, 1, 20, Ct);

        var student = Assert.Single(result);
        Assert.Equal(matchingCode, student.StudentCode);
    }

    [Fact]
    public async Task TC025_PublishAnnouncement_CreatesOneNotificationPerSubscribedUser()
    {
        var suffix = Suffix();
        var channelName = $"TC25{suffix}";
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        var channel = new AnnouncementChannel { Name = channelName };
        db.AnnouncementChannels.Add(channel);
        await db.SaveChangesAsync(Ct);

        const int subscriberCount = 3;
        var userIds = new List<string>(subscriberCount);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        for (var index = 0; index < subscriberCount; index++)
        {
            var user = new ApplicationUser { UserName = $"tc025-{suffix}-{index}@example.com", Email = $"tc025-{suffix}-{index}@example.com", EmailConfirmed = true };
            var created = await users.CreateAsync(user, "ValidPass1!");
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(x => x.Description)));
            userIds.Add(user.Id);
            db.ChannelSubscriptions.Add(new ChannelSubscription { ApplicationUserId = user.Id, ChannelId = channel.ChannelId });
        }
        await db.SaveChangesAsync(Ct);

        var service = scope.ServiceProvider.GetRequiredService<IAnnouncementService>();
        var published = await service.PublishAsync(channel.ChannelId, $"Title {suffix}", "Body", "publisher", Ct);
        Assert.True(published.Succeeded);

        var announcementId = await db.Announcements.Where(x => x.ChannelId == channel.ChannelId).OrderByDescending(x => x.AnnouncementId).Select(x => x.AnnouncementId).FirstAsync(Ct);
        var notifications = await db.Notifications.Where(x => x.AnnouncementId == announcementId).ToListAsync(Ct);
        Assert.Equal(subscriberCount, notifications.Count);
        Assert.Equal(userIds.OrderBy(x => x), notifications.Select(x => x.RecipientUserId).OrderBy(x => x));
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..10];

    private async Task<int> CreateProgramAsync(string code)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        db.Programs.Add(new SIMS.Domain.Program { ProgramCode = code, ProgramName = code, TuitionFeePerCredit = 100m });
        await db.SaveChangesAsync(Ct);
        return await db.Programs.Where(x => x.ProgramCode == code).Select(x => x.ProgramId).SingleAsync(Ct);
    }

    private async Task CreateStudentAsync(string code, int programId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        db.Students.Add(new Student { StudentCode = code, FirstName = "Test", LastName = "Student", Email = $"{code}@example.com", DateOfBirth = new DateTime(2000, 1, 1), ProgramId = programId });
        await db.SaveChangesAsync(Ct);
    }
}
