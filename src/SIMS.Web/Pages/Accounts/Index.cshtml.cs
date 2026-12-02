using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Web.Pages.Accounts;
[Authorize(Policy = "AdminOnly")]
public sealed class IndexModel(IAccountService accounts) : PageModel
{
 public const int PageSize = 20;
 [BindProperty] public InputModel Input { get; set; } = new();
 public SelectList Students { get; private set; } = null!;
 public IReadOnlyList<AccountDto> Accounts { get; private set; } = [];
 public int PageNumber { get; private set; } = 1;
 public string? SuccessMessage { get; private set; }

 public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default) { PageNumber = Math.Max(page, 1); await LoadAsync(cancellationToken); SuccessMessage = TempData["SuccessMessage"] as string; }

 public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
 {
  ValidateInput();
  if (!ModelState.IsValid) { await LoadAsync(cancellationToken); return Page(); }
  var role = Enum.Parse<UserRole>(Input.Role, true); var result = await accounts.CreateAsync(new CreateAccountRequest(Input.Email, Input.Password, role, Input.FirstName, Input.LastName, Input.StaffNumber ?? string.Empty, Input.StudentId), cancellationToken);
  if (!result.Succeeded) { ModelState.AddModelError(string.Empty, result.Error!.Message); await LoadAsync(cancellationToken); return Page(); }
  TempData["SuccessMessage"] = $"Account created: {Input.Email}"; return RedirectToPage(new { page = 1 });
 }

 private async Task LoadAsync(CancellationToken cancellationToken) { Students = new SelectList(await accounts.ListStudentsWithoutAccountAsync(cancellationToken), nameof(StudentDto.StudentId), nameof(StudentDto.StudentCode)); Accounts = await accounts.ListAsync(PageNumber, PageSize, cancellationToken); }
 private void ValidateInput()
 {
  if (!new EmailAddressAttribute().IsValid(Input.Email)) ModelState.AddModelError("Input.Email", "Enter a valid email address.");
  if (string.IsNullOrWhiteSpace(Input.Password) || Input.Password.Length < 8 || !Input.Password.Any(char.IsUpper) || !Input.Password.Any(char.IsLower) || !Input.Password.Any(char.IsDigit) || Input.Password.All(char.IsLetterOrDigit)) ModelState.AddModelError("Input.Password", "Password must be at least 8 characters and include uppercase, lowercase, a number, and a special character.");
  if (string.IsNullOrWhiteSpace(Input.FirstName) || string.IsNullOrWhiteSpace(Input.LastName)) ModelState.AddModelError("Input.FirstName", "This field is required.");
  if (!Regex.IsMatch(Input.FirstName ?? string.Empty, "^[\\p{L} ]+$") || !Regex.IsMatch(Input.LastName ?? string.Empty, "^[\\p{L} ]+$")) ModelState.AddModelError("Input.LastName", "Name may contain letters and spaces only.");
  if (Input.Role == nameof(UserRole.Lecturer) && (string.IsNullOrWhiteSpace(Input.StaffNumber) || Input.StaffNumber.Length > 20)) ModelState.AddModelError("Input.StaffNumber", "Staff number is required and must be at most 20 characters.");
  if (Input.Role == nameof(UserRole.Student) && !Input.StudentId.HasValue) ModelState.AddModelError("Input.StudentId", "Please select a student.");
 }

 public sealed class InputModel
 {
  [Required, EmailAddress] public string Email { get; set; } = string.Empty;
  [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
  [Required] public string Role { get; set; } = nameof(UserRole.Student);
  [Required] public string FirstName { get; set; } = string.Empty;
  [Required] public string LastName { get; set; } = string.Empty;
  public string? StaffNumber { get; set; }
  public int? StudentId { get; set; }
 }
}
