using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public static class SeedData
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        await db.Database.MigrateAsync();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "Admin", "Lecturer", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var email = configuration["Seed:AdminEmail"] ??
                    Environment.GetEnvironmentVariable("Seed__AdminEmail");
        var password = configuration["Seed:AdminPassword"] ??
                       Environment.GetEnvironmentVariable("Seed__AdminPassword");

        if (!string.IsNullOrWhiteSpace(email) &&
            !string.IsNullOrWhiteSpace(password) &&
            await userManager.FindByEmailAsync(email) is null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, "Admin");
            }
        }

        foreach (var channel in new[] { "All", "Student", "Lecturer" })
        {
            if (!await db.AnnouncementChannels.AnyAsync(x => x.Name == channel))
            {
                db.AnnouncementChannels.Add(
                    new AnnouncementChannel
                    {
                        Name = channel
                    });
            }
        }

        if (!await db.Programs.AnyAsync(x => x.ProgramCode == "IT"))
        {
            db.Programs.Add(
                new Program
                {
                    ProgramCode = "IT",
                    ProgramName = "Information Technology",
                    TuitionFeePerCredit = 1000000m
                });
        }

        await db.SaveChangesAsync();
        var channels = await db.AnnouncementChannels.ToDictionaryAsync(x => x.Name);

        foreach (var user in await userManager.Users.ToListAsync())
        {
            var roles = await userManager.GetRolesAsync(user);
            var names = roles.Contains("Student")
                ? new[] { "All", "Student" }
                : roles.Contains("Lecturer")
                    ? new[] { "All", "Lecturer" }
                    : new[] { "All" };

            foreach (var name in names)
            {
                if (!await db.ChannelSubscriptions.AnyAsync(
                        x => x.ApplicationUserId == user.Id &&
                             x.ChannelId == channels[name].ChannelId))
                {
                    db.ChannelSubscriptions.Add(
                        new ChannelSubscription
                        {
                            ApplicationUserId = user.Id,
                            ChannelId = channels[name].ChannelId
                        });
                }
            }
        }

        await db.SaveChangesAsync();
    }
}
