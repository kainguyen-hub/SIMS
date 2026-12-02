using System.Collections.Concurrent;
using System.Globalization;
using System.Threading.Channels;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class ImportSettings
{
    public int BatchSize { get; set; } = 1000;
    public string DuplicateStrategy { get; set; } = "Skip";
    public int QueueCapacity { get; set; } = 100;
    public int MaxFileSizeMb { get; set; } = 50;
}

public sealed class ImportJobQueue(IOptions<ImportSettings> options) : IImportJobQueue
{
    private readonly Channel<Guid> channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(options.Value.QueueCapacity) { FullMode = BoundedChannelFullMode.Wait });
    public ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken) => channel.Writer.WriteAsync(jobId, cancellationToken);
    public ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken) => channel.Reader.ReadAsync(cancellationToken);
}

public sealed class ImportJobService(SimsDbContext db, IImportJobQueue queue, IHostEnvironment environment, IOptions<ImportSettings> options) : IImportJobService
{
    public async Task<Result<ImportJobDto>> CreateAsync(string fileName, Stream content, string userId, CancellationToken cancellationToken)
    {
        if (!string.Equals(Path.GetExtension(fileName), ".csv", StringComparison.OrdinalIgnoreCase)) return Result<ImportJobDto>.Failure("INVALID_FILE_TYPE", "Please choose a .csv file.");
        var uploads = Path.Combine(environment.ContentRootPath, "uploads"); Directory.CreateDirectory(uploads);
        var jobId = Guid.NewGuid(); var storedFile = Path.Combine(uploads, jobId + ".csv");
        await using (var output = File.Create(storedFile)) await content.CopyToAsync(output, cancellationToken);
        var job = new ImportJob { JobId = jobId, FileName = Path.GetFileName(fileName), Status = ImportJobStatus.Pending, CreatedAt = DateTime.UtcNow, CreatedByUserId = userId };
        db.ImportJobs.Add(job); await db.SaveChangesAsync(cancellationToken); await queue.EnqueueAsync(jobId, cancellationToken);
        return Result<ImportJobDto>.Success(ToDto(job));
    }

    public async Task<IReadOnlyList<ImportJobDto>> ListAsync(int page, int pageSize, CancellationToken cancellationToken) => await db.ImportJobs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100)).Take(Math.Clamp(pageSize, 1, 100)).Select(x => new ImportJobDto(x.JobId, x.FileName, x.Status, x.TotalRows, x.SuccessRows, x.FailedRows, x.CreatedAt, x.FinishedAt, x.ErrorMessage)).ToListAsync(cancellationToken);
    public async Task<ImportJobDto?> GetAsync(Guid jobId, CancellationToken cancellationToken) => await db.ImportJobs.AsNoTracking().Where(x => x.JobId == jobId).Select(x => new ImportJobDto(x.JobId, x.FileName, x.Status, x.TotalRows, x.SuccessRows, x.FailedRows, x.CreatedAt, x.FinishedAt, x.ErrorMessage)).SingleOrDefaultAsync(cancellationToken);
    public async Task<IReadOnlyList<ImportErrorDto>> ListErrorsAsync(Guid jobId, int page, int pageSize, CancellationToken cancellationToken) => await db.ImportErrors.AsNoTracking().Where(x => x.JobId == jobId).OrderBy(x => x.RowNumber).Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100)).Take(Math.Clamp(pageSize, 1, 100)).Select(x => new ImportErrorDto(x.RowNumber, x.ErrorCode, x.ErrorMessage)).ToListAsync(cancellationToken);
    public async Task<Result> CancelAsync(Guid jobId, CancellationToken cancellationToken) { var job = await db.ImportJobs.SingleOrDefaultAsync(x => x.JobId == jobId, cancellationToken); if (job is null) return Result.Failure("IMPORT_NOT_FOUND", "Import job was not found."); if (job.Status is not (ImportJobStatus.Pending or ImportJobStatus.Processing)) return Result.Failure("IMPORT_NOT_CANCELLABLE", "This import job cannot be cancelled."); job.Status = ImportJobStatus.Cancelled; job.FinishedAt = DateTime.UtcNow; await db.SaveChangesAsync(cancellationToken); return Result.Success(); }
    private static ImportJobDto ToDto(ImportJob job) => new(job.JobId, job.FileName, job.Status, job.TotalRows, job.SuccessRows, job.FailedRows, job.CreatedAt, job.FinishedAt, job.ErrorMessage);
}

public sealed class ImportWorker(IServiceScopeFactory scopeFactory, IImportJobQueue queue, IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            Guid jobId; try { jobId = await queue.DequeueAsync(stoppingToken); } catch (OperationCanceledException) { break; }
            try { await ProcessAsync(jobId, stoppingToken); } catch (Exception exception) { AppLogger.Instance.Error($"Import job {jobId} failed: {exception.Message}"); }
        }
    }

    private async Task ProcessAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<SimsDbContext>(); var environment = scope.ServiceProvider.GetRequiredService<IHostEnvironment>(); var job = await db.ImportJobs.SingleOrDefaultAsync(x => x.JobId == jobId, cancellationToken); if (job is null || job.Status == ImportJobStatus.Cancelled) return;
        job.Status = ImportJobStatus.Processing; await db.SaveChangesAsync(cancellationToken); var path = Path.Combine(environment.ContentRootPath, "uploads", jobId + ".csv"); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var reader = new StreamReader(path); using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true, MissingFieldFound = null, HeaderValidated = null });
            if (!await csv.ReadAsync()) throw new InvalidDataException("INVALID_HEADER: The CSV file is empty."); csv.ReadHeader(); var expected = new[] { "StudentCode", "FirstName", "LastName", "Email", "DateOfBirth", "ProgramCode" }; if (csv.HeaderRecord is null || !expected.SequenceEqual(csv.HeaderRecord, StringComparer.Ordinal)) throw new InvalidDataException("INVALID_HEADER: The CSV header is invalid.");
            var rowNumber = 1; while (await csv.ReadAsync()) { cancellationToken.ThrowIfCancellationRequested(); rowNumber++; job.TotalRows++; var code = csv.GetField("StudentCode")?.Trim() ?? string.Empty; var first = csv.GetField("FirstName")?.Trim() ?? string.Empty; var last = csv.GetField("LastName")?.Trim() ?? string.Empty; var email = csv.GetField("Email")?.Trim() ?? string.Empty; var dob = csv.GetField("DateOfBirth")?.Trim() ?? string.Empty; var programCode = csv.GetField("ProgramCode")?.Trim() ?? string.Empty; var error = ValidateRow(code, first, last, email, dob, programCode, seen, db, cancellationToken); if (error is not null) { db.ImportErrors.Add(new ImportError { JobId = jobId, RowNumber = rowNumber, ErrorCode = error.Value.Code, ErrorMessage = error.Value.Message }); job.FailedRows++; } else { var programId = await db.Programs.Where(x => x.ProgramCode == programCode).Select(x => x.ProgramId).SingleAsync(cancellationToken); db.Students.Add(new Student { StudentCode = code, FirstName = first, LastName = last, Email = email, DateOfBirth = DateTime.ParseExact(dob, "yyyy-MM-dd", CultureInfo.InvariantCulture), ProgramId = programId }); job.SuccessRows++; } if ((job.TotalRows % 100) == 0) await db.SaveChangesAsync(cancellationToken); }
            await db.SaveChangesAsync(cancellationToken); job.Status = job.FailedRows > 0 ? ImportJobStatus.CompletedWithErrors : ImportJobStatus.Completed; job.FinishedAt = DateTime.UtcNow; await db.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) { job.Status = ImportJobStatus.Cancelled; job.FinishedAt = DateTime.UtcNow; await db.SaveChangesAsync(CancellationToken.None); }
        catch (Exception exception) { job.Status = ImportJobStatus.Failed; job.ErrorMessage = exception.Message[..Math.Min(exception.Message.Length, 1000)]; job.FinishedAt = DateTime.UtcNow; await db.SaveChangesAsync(CancellationToken.None); AppLogger.Instance.Error($"Import job {jobId} failed: {exception.Message}"); }
    }

    private static (string Code, string Message)? ValidateRow(string code, string first, string last, string email, string date, string program, HashSet<string> seen, SimsDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(last) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(date) || string.IsNullOrWhiteSpace(program)) return ("REQUIRED", "This field is required."); if (!seen.Add(code)) return ("DUPLICATE_IN_FILE", "Student code is duplicated in the file."); if (db.Students.Any(x => x.StudentCode == code)) return ("DUPLICATE_SKIPPED", "Student code already exists."); if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) return ("INVALID_DATE", "Date of birth must use yyyy-MM-dd."); return null;
    }
}

public sealed class AppLogger
{
    private static readonly Lazy<AppLogger> Lazy = new(() => new AppLogger()); private readonly object sync = new(); private AppLogger() { }
    public static AppLogger Instance => Lazy.Value;
    public void Info(string message) => Write("Info", message); public void Warning(string message) => Write("Warning", message); public void Error(string message) => Write("Error", message);
    private void Write(string level, string message) { lock (sync) { Directory.CreateDirectory("logs"); File.AppendAllText(Path.Combine("logs", $"app-{DateTime.UtcNow:yyyyMMdd}.log"), $"{DateTime.UtcNow:O} [{level}] {message}{Environment.NewLine}"); } }
}
