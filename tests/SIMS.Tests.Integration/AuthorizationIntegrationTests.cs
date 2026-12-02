using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain;
using SIMS.Infrastructure;
using DomainProgram = SIMS.Domain.Program;

namespace SIMS.Tests.Integration;

[Collection("SIMS integration")]
public sealed class AuthorizationIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;
    private static readonly CancellationToken Ct = CancellationToken.None;

    public AuthorizationIntegrationTests(CustomWebApplicationFactory factory) => this.factory = factory;

    [Fact]
    public async Task TC007_Login_ValidCredentials_RedirectsAwayFromLogin()
    {
        var suffix = Suffix();
        var email = $"tc007-{suffix}@example.com";
        const string password = "ValidPass1!";
        await CreateUserAsync(email, password, "Student");
        using var client = CreateClient();
        var token = await GetAntiforgeryTokenAsync(client);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email, ["Password"] = password, ["__RequestVerificationToken"] = token
        });
        var response = await client.PostAsync("/Account/Login", form);

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task TC008_Login_WrongPassword_StaysOnLoginPageWithoutAuthCookie()
    {
        var suffix = Suffix();
        var email = $"tc008-{suffix}@example.com";
        await CreateUserAsync(email, "ValidPass1!", "Student");
        using var client = CreateClient();
        var token = await GetAntiforgeryTokenAsync(client);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email, ["Password"] = "WrongPass1!", ["__RequestVerificationToken"] = token
        });

        var response = await client.PostAsync("/Account/Login", form);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(x => x.Contains("SIMS.Auth", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task TC009_Student_AccountsPage_ReturnsForbidden()
    {
        var suffix = Suffix();
        var email = $"tc009-{suffix}@example.com";
        await CreateUserAsync(email, "ValidPass1!", "Student");
        using var client = await SignInAsync(email, "ValidPass1!");

        var response = await client.GetAsync("/Accounts");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TC010_Student_OtherStudentProfile_ReturnsForbidden()
    {
        var suffix = Suffix();
        var programId = await EnsureProgramAsync($"TC10-{suffix}");
        var first = await CreateStudentAsync($"TC10A{suffix}", programId);
        var second = await CreateStudentAsync($"TC10B{suffix}", programId);
        var email = $"tc010-{suffix}@example.com";
        await CreateUserAsync(email, "ValidPass1!", "Student", first.StudentId);
        using var client = await SignInAsync(email, "ValidPass1!");

        var response = await client.GetAsync($"/Students/Details/{second.StudentId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TC011_Lecturer_StudentOutsideTheirCourses_ReturnsForbidden()
    {
        var suffix = Suffix();
        var programId = await EnsureProgramAsync($"TC11-{suffix}");
        var student = await CreateStudentAsync($"TC11{suffix}", programId);
        var email = $"tc011-{suffix}@example.com";
        await CreateUserAsync(email, "ValidPass1!", "Lecturer", null, $"TC11STAFF{suffix}");
        using var client = await SignInAsync(email, "ValidPass1!");

        var response = await client.GetAsync($"/Students/Details/{student.StudentId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private HttpClient CreateClient() => factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    private static string Suffix() => Guid.NewGuid().ToString("N")[..10];

    private async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"", RegexOptions.IgnoreCase);
        Assert.True(match.Success, "The login page did not contain an antiforgery token.");
        return match.Groups[1].Value;
    }

    private async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = CreateClient();
        var token = await GetAntiforgeryTokenAsync(client);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = email, ["Password"] = password, ["__RequestVerificationToken"] = token });
        var response = await client.PostAsync("/Account/Login", form);
        Assert.False(response.StatusCode == HttpStatusCode.OK, $"Login failed with {response.StatusCode}; redirect={response.Headers.Location}");
        return client;
    }

    private async Task<(string Id, string Email)> CreateUserAsync(string email, string password, string role, int? studentId = null, string? staffNumber = null)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(x => x.Description)));
        if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));
        var roleResult = await users.AddToRoleAsync(user, role);
        Assert.True(roleResult.Succeeded, string.Join("; ", roleResult.Errors.Select(x => x.Description)));
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        if (studentId.HasValue) { var student = await db.Students.FindAsync([studentId.Value], Ct); Assert.NotNull(student); student!.ApplicationUserId = user.Id; }
        if (role == "Lecturer") db.Lecturers.Add(new Lecturer { StaffNumber = staffNumber!, FirstName = "Test", LastName = "Lecturer", Email = email, ApplicationUserId = user.Id });
        await db.SaveChangesAsync(Ct);
        return (user.Id, email);
    }

    private async Task<int> EnsureProgramAsync(string code)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        db.Programs.Add(new DomainProgram { ProgramCode = code, ProgramName = code, TuitionFeePerCredit = 100m }); await db.SaveChangesAsync(Ct); return (await db.Programs.SingleAsync(x => x.ProgramCode == code, Ct)).ProgramId;
    }

    private async Task<Student> CreateStudentAsync(string code, int programId)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        var student = new Student { StudentCode = code, FirstName = "Test", LastName = "Student", Email = $"{code}@example.com", DateOfBirth = new DateTime(2000, 1, 1), ProgramId = programId }; db.Students.Add(student); await db.SaveChangesAsync(Ct); return student;
    }
}
