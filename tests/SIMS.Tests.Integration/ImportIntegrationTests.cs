using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SIMS.Application;
using SIMS.Domain;
using SIMS.Infrastructure;

namespace SIMS.Tests.Integration;

[Collection("SIMS integration")]
public sealed class ImportIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;
    private static readonly CancellationToken Ct = CancellationToken.None;

    public ImportIntegrationTests(CustomWebApplicationFactory factory) => this.factory = factory;

    [Fact]
    public async Task TC017_ImportSampleFile_CompletesWithTwentySuccessfulRows()
    {
        var suffix = Suffix();
        var programCode = $"P{suffix}";
        await CreateProgramAsync(programCode);
        var admin = await CreateAdminAsync($"tc017-{suffix}@example.com");
        var source = await CreateSampleCopyAsync(suffix, programCode);
        try
        {
            var job = await UploadAsync(admin, source, "students.csv");
            job = await WaitForFinalStatusAsync(admin.UserId, job.JobId);
            Assert.Equal(ImportJobStatus.Completed, job.Status);
            Assert.Equal(20, job.SuccessRows);
            Assert.Equal(0, job.FailedRows);
        }
        finally { File.Delete(source); }
    }

    [Fact]
    public async Task TC018_ImportMissingFirstName_CompletesWithRowError()
    {
        var suffix = Suffix();
        var programCode = $"P{suffix}";
        await CreateProgramAsync(programCode);
        var admin = await CreateAdminAsync($"tc018-{suffix}@example.com");
        var source = await CreateSampleCopyAsync(suffix, programCode);
        var lines = await File.ReadAllLinesAsync(source);
        lines[1] = lines[1].Replace(",An,", ",,", StringComparison.Ordinal);
        await File.WriteAllLinesAsync(source, lines);
        try
        {
            var job = await UploadAsync(admin, source, "missing-first-name.csv");
            job = await WaitForFinalStatusAsync(admin.UserId, job.JobId);
            Assert.Equal(ImportJobStatus.CompletedWithErrors, job.Status);
            Assert.Equal(1, job.FailedRows);
            using var scope = factory.Services.CreateScope();
            var errors = await scope.ServiceProvider.GetRequiredService<IImportJobService>().ListErrorsAsync(job.JobId, 1, 20, Ct);
            var error = Assert.Single(errors);
            Assert.Equal(2, error.RowNumber);
            Assert.Equal("REQUIRED", error.ErrorCode);
        }
        finally { File.Delete(source); }
    }

    [Fact]
    public async Task TC019_ImportExistingStudent_FollowsConfiguredDuplicateStrategy()
    {
        var suffix = Suffix();
        var programCode = $"P{suffix}";
        await CreateProgramAsync(programCode);
        var existingCode = $"D{suffix}";
        await CreateStudentAsync(existingCode, programCode, "Original");
        var admin = await CreateAdminAsync($"tc019-{suffix}@example.com");
        var source = Path.Combine(Path.GetTempPath(), $"tc019-{suffix}.csv");
        await File.WriteAllTextAsync(source, $"StudentCode,FirstName,LastName,Email,DateOfBirth,ProgramCode\n{existingCode},Updated,Student,updated-{suffix}@example.com,2000-01-01,{programCode}\n");
        try
        {
            var job = await UploadAsync(admin, source, "duplicate.csv");
            job = await WaitForFinalStatusAsync(admin.UserId, job.JobId);
            var strategy = factory.Services.GetRequiredService<IOptions<ImportSettings>>().Value.DuplicateStrategy;
            if (string.Equals(strategy, "Update", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Equal(ImportJobStatus.Completed, job.Status);
                Assert.Equal(1, job.SuccessRows);
                Assert.Equal(0, job.FailedRows);
                using var scope = factory.Services.CreateScope();
                var student = await scope.ServiceProvider.GetRequiredService<SimsDbContext>().Students.SingleAsync(x => x.StudentCode == existingCode, Ct);
                Assert.Equal("Updated", student.FirstName);
            }
            else
            {
                Assert.Equal(ImportJobStatus.CompletedWithErrors, job.Status);
                Assert.Equal(1, job.FailedRows);
                using var scope = factory.Services.CreateScope();
                var error = Assert.Single(await scope.ServiceProvider.GetRequiredService<IImportJobService>().ListErrorsAsync(job.JobId, 1, 20, Ct));
                Assert.Equal("DUPLICATE_SKIPPED", error.ErrorCode);
            }
        }
        finally { File.Delete(source); }
    }

    [Fact]
    public async Task TC020_ImportWrongHeader_FailsAndApplicationRemainsAvailable()
    {
        var suffix = Suffix();
        var admin = await CreateAdminAsync($"tc020-{suffix}@example.com");
        var source = Path.Combine(Path.GetTempPath(), $"tc020-{suffix}.csv");
        await File.WriteAllTextAsync(source, "Wrong,Header\nvalue,value\n");
        try
        {
            var job = await UploadAsync(admin, source, "wrong-header.csv");
            job = await WaitForFinalStatusAsync(admin.UserId, job.JobId);
            Assert.Equal(ImportJobStatus.Failed, job.Status);
            Assert.Contains("INVALID_HEADER", job.ErrorMessage ?? string.Empty);
            using var client = CreateClient();
            var response = await client.GetAsync("/Account/Login");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally { File.Delete(source); }
    }

    private HttpClient CreateClient() => factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    private static string Suffix() => Guid.NewGuid().ToString("N")[..10];

    private async Task<(string UserId, HttpClient Client)> CreateAdminAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, "ValidPass1!");
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(x => x.Description)));
        var roleResult = await users.AddToRoleAsync(user, "Admin");
        Assert.True(roleResult.Succeeded, string.Join("; ", roleResult.Errors.Select(x => x.Description)));
        var client = CreateClient();
        var token = await AntiforgeryAsync(client);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = email, ["Password"] = "ValidPass1!", ["__RequestVerificationToken"] = token });
        var response = await client.PostAsync("/Account/Login", form);
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        return (user.Id, client);
    }

    private async Task<ImportJobDto> UploadAsync((string UserId, HttpClient Client) admin, string path, string fileName)
    {
        var token = await AntiforgeryAsync(admin.Client, "/Import");
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(token), "__RequestVerificationToken");
        var file = new StreamContent(File.OpenRead(path));
        form.Add(file, "CsvFile", fileName);
        var response = await admin.Client.PostAsync("/Import", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IImportJobService>();
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline)
        {
            var job = (await service.ListAsync(1, 100, Ct)).FirstOrDefault(x => x.FileName == fileName);
            if (job is not null) return job;
            await Task.Delay(50);
        }
        throw new Xunit.Sdk.XunitException("The uploaded import job was not created before the timeout.");
    }

    private async Task<ImportJobDto> WaitForFinalStatusAsync(string userId, Guid jobId)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IImportJobService>();
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            var job = await service.GetAsync(jobId, Ct);
            Assert.NotNull(job);
            if (job!.Status is ImportJobStatus.Completed or ImportJobStatus.CompletedWithErrors or ImportJobStatus.Failed or ImportJobStatus.Cancelled) return job;
            await Task.Delay(100);
        }
        throw new Xunit.Sdk.XunitException($"Import job {jobId} did not reach a final status within 30 seconds.");
    }

    private async Task<string> AntiforgeryAsync(HttpClient client, string path = "/Account/Login")
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"", RegexOptions.IgnoreCase);
        Assert.True(match.Success, "The page did not contain an antiforgery token.");
        return match.Groups[1].Value;
    }

    private async Task<string> CreateSampleCopyAsync(string suffix, string programCode)
    {
        var source = Path.Combine(FindSolutionRoot(), "src", "SIMS.Web", "wwwroot", "samples", "students_sample.csv");
        var target = Path.Combine(Path.GetTempPath(), $"students-{suffix}.csv");
        var lines = await File.ReadAllLinesAsync(source);
        for (var index = 1; index < lines.Length; index++)
        {
            var fields = lines[index].Split(',');
            fields[0] = $"{fields[0]}{suffix}";
            fields[5] = programCode;
            lines[index] = string.Join(',', fields);
        }
        await File.WriteAllLinesAsync(target, lines);
        return target;
    }

    private static string FindSolutionRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SIMS.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Could not locate the solution root.");
    }

    private async Task CreateProgramAsync(string code)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        db.Programs.Add(new SIMS.Domain.Program { ProgramCode = code, ProgramName = code, TuitionFeePerCredit = 100m });
        await db.SaveChangesAsync(Ct);
    }

    private async Task CreateStudentAsync(string code, string programCode, string firstName)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>();
        var programId = await db.Programs.Where(x => x.ProgramCode == programCode).Select(x => x.ProgramId).SingleAsync(Ct);
        db.Students.Add(new Student { StudentCode = code, FirstName = firstName, LastName = "Student", Email = $"{code}@example.com", DateOfBirth = new DateTime(2000, 1, 1), ProgramId = programId });
        await db.SaveChangesAsync(Ct);
    }
}
