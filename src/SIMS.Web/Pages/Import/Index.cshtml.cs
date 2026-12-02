using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;
using SIMS.Infrastructure;

namespace SIMS.Web.Pages.Import;
[Authorize(Policy = "AdminOnly")]
public sealed class IndexModel(IImportJobService importJobs) : PageModel
{
 public const int PageSize = 20;
 [BindProperty] public IFormFile? CsvFile { get; set; }
 public IReadOnlyList<ImportJobDto> Jobs { get; private set; } = [];
 public int PageNumber { get; private set; } = 1;
 public bool HasRunningJobs => Jobs.Any(x => x.Status is SIMS.Domain.ImportJobStatus.Pending or SIMS.Domain.ImportJobStatus.Processing);
 public string? SuccessMessage { get; private set; }
 public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default) 
    { 
        PageNumber = Math.Max(page, 1); 
        Jobs = await importJobs.ListAsync(PageNumber, PageSize, cancellationToken); 
        SuccessMessage = TempData["SuccessMessage"] as string; 
    }
 public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
 {
  if (CsvFile is null || CsvFile.Length == 0 || !string.Equals(Path.GetExtension(CsvFile.FileName), ".csv", StringComparison.OrdinalIgnoreCase)) 
        { 
            ModelState.AddModelError(nameof(CsvFile), "Please choose a .csv file.");
            await OnGetAsync(1, cancellationToken);
            return Page(); 
        }

  var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty; 
        var fileName = Path.GetFileName(CsvFile.FileName); 
        AppLogger.Instance.Info($"Import upload started: {fileName}"); 
        await using var stream = CsvFile.OpenReadStream(); 
        var result = await importJobs.CreateAsync(fileName, stream, userId, cancellationToken); 
        AppLogger.Instance.Info($"Import upload completed: {fileName}; result={result.Succeeded}");

  if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Error!.Message); await OnGetAsync(1, cancellationToken); return Page(); }
  TempData["SuccessMessage"] = "File uploaded. Import is queued."; return RedirectToPage();
 }
}
