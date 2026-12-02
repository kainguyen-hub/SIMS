using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Web.Pages.Import;

[Authorize(Policy = "AdminOnly")]
public sealed class DetailsModel(IImportJobService importJobs) : PageModel
{
    public const int PageSize = 20;
    [BindProperty(SupportsGet = true)] public Guid Id { get; set; }
    public ImportJobDto? Job { get; private set; }
    public IReadOnlyList<ImportErrorDto> Errors { get; private set; } = [];
    public int PageNumber { get; private set; } = 1;
    public bool IsCancellable => Job?.Status is ImportJobStatus.Pending or ImportJobStatus.Processing;

    public async Task<IActionResult> OnGetAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        PageNumber = Math.Max(page, 1); Job = await importJobs.GetAsync(Id, cancellationToken); if (Job is null) return NotFound(); Errors = await importJobs.ListErrorsAsync(Id, PageNumber, PageSize, cancellationToken); return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(CancellationToken cancellationToken)
    {
        var result = await importJobs.CancelAsync(Id, cancellationToken); if (!result.Succeeded) ModelState.AddModelError(string.Empty, result.Error!.Message); return RedirectToPage(new { id = Id });
    }
}
