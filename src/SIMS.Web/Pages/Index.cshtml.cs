using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IDashboardQueryService _dashboard;

    public DashboardDto Dashboard { get; private set; } = new(0, 0, 0, 0, 0, 0, 0);
    public IndexModel(IDashboardQueryService dashboard) => _dashboard = dashboard;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true) return;
        var role = User.IsInRole("Admin") ? UserRole.Admin : User.IsInRole("Lecturer") ? UserRole.Lecturer : UserRole.Student;
        Dashboard = await _dashboard.GetAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty, role, cancellationToken);
    }
}
