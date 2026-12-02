using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Web.Pages.Payments;

[Authorize]
public sealed class IndexModel(
    IStudentRepository students,
    IPaymentRepository payments,
    IPaymentService paymentService) : PageModel
{
    public const int PageSize = 20;

    [BindProperty]
    public decimal Amount { get; set; }

    [BindProperty]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    public decimal Balance { get; private set; }
    public IReadOnlyList<PaymentDto> PaymentHistory { get; private set; } = [];
    public int PageNumber { get; private set; } = 1;
    public string? SuccessMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(
        int page = 1,
        CancellationToken ct = default)
    {
        if (User.IsInRole("Lecturer"))
        {
            return Forbid();
        }

        PageNumber = Math.Max(page, 1);
        await LoadAsync(ct);
        SuccessMessage = TempData["SuccessMessage"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var studentId = await GetCurrentStudentIdAsync(ct);

        if (!studentId.HasValue)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your account is not linked to a student record.");
            await LoadAsync(ct);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await paymentService.PayAsync(
            new PaymentRequest(
                studentId.Value,
                Amount,
                Method,
                userId),
            ct);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                $"{result.Error!.Code}: {result.Error.Message}");
            await LoadAsync(ct);
            return Page();
        }

        TempData["SuccessMessage"] = result.Value!.Message;
        return RedirectToPage();
    }

    private async Task<int?> GetCurrentStudentIdAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return userId is null
            ? null
            : await students.GetIdByApplicationUserIdAsync(userId, ct);
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        if (User.IsInRole("Admin"))
        {
            PaymentHistory = await payments.ListAsync(
                null,
                PageNumber,
                PageSize,
                ct);
            return;
        }

        var studentId = await GetCurrentStudentIdAsync(ct);

        if (!studentId.HasValue)
        {
            return;
        }

        Balance = await payments.GetBalanceAsync(studentId.Value, ct);
        PaymentHistory = await payments.ListAsync(
            studentId.Value,
            PageNumber,
            PageSize,
            ct);
    }
}
