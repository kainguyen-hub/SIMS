using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SIMS.Application;

namespace SIMS.Web.Pages.Announcements;

[Authorize]
public sealed class IndexModel(IAnnouncementService announcements) : PageModel
{
    public const int PageSize = 20;

    [BindProperty]
    public string Title { get; set; } = string.Empty;

    [BindProperty]
    public string Body { get; set; } = string.Empty;

    [BindProperty]
    public int ChannelId { get; set; }

    public IReadOnlyList<AnnouncementChannelDto> Channels { get; private set; } = [];
    public IReadOnlyList<AnnouncementDto> PublishedAnnouncements { get; private set; } = [];
    public IReadOnlyList<NotificationDto> Notifications { get; private set; } = [];
    public int PageNumber { get; private set; } = 1;
    public string? SuccessMessage { get; private set; }

    public async Task OnGetAsync(
        int page = 1,
        CancellationToken ct = default)
    {
        PageNumber = Math.Max(page, 1);
        await LoadAsync(ct);
        SuccessMessage = TempData["SuccessMessage"] as string;
    }

    public async Task<IActionResult> OnPostPublishAsync(CancellationToken ct)
    {
        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 200)
        {
            ModelState.AddModelError(
                nameof(Title),
                "Title is required and must be 200 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(Body) || Body.Length > 4000)
        {
            ModelState.AddModelError(
                nameof(Body),
                "Body is required and must be 4000 characters or fewer.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(ct);
            return Page();
        }

        var result = await announcements.PublishAsync(
            ChannelId,
            Title,
            Body,
            CurrentUserId(),
            ct);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            await LoadAsync(ct);
            return Page();
        }

        var channel = Channels.FirstOrDefault(x => x.ChannelId == ChannelId)?.Name
                      ?? "selected channel";
        TempData["SuccessMessage"] = $"Announcement published to {channel}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubscribeAsync(
        int channelId,
        CancellationToken ct)
    {
        var result = await announcements.SubscribeAsync(
            channelId,
            CurrentUserId(),
            ct);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error!.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUnsubscribeAsync(
        int channelId,
        CancellationToken ct)
    {
        var result = await announcements.UnsubscribeAsync(
            channelId,
            CurrentUserId(),
            ct);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error!.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMarkReadAsync(
        int notificationId,
        CancellationToken ct)
    {
        var result = await announcements.MarkReadAsync(
            notificationId,
            CurrentUserId(),
            ct);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error!.Message;
        }

        return RedirectToPage();
    }

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private async Task LoadAsync(CancellationToken ct)
    {
        var userId = CurrentUserId();
        Channels = await announcements.ListChannelsAsync(userId, ct);
        PublishedAnnouncements = await announcements.ListAsync(PageNumber, PageSize, ct);
        Notifications = await announcements.ListNotificationsAsync(
            userId,
            PageNumber,
            PageSize,
            ct);
    }
}
