using Microsoft.EntityFrameworkCore;
using SIMS.Application;

namespace SIMS.Infrastructure;

public sealed class NotificationRepository(SimsDbContext db) : INotificationRepository
{
    public async Task<IReadOnlyList<NotificationDto>> ListAsync(
        string userId,
        int page,
        int pageSize,
        CancellationToken ct) => await db.Notifications
        .AsNoTracking()
        .Where(x => x.RecipientUserId == userId)
        .OrderByDescending(x => x.CreatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(
            x => new NotificationDto(
                x.NotificationId,
                x.Announcement.Title,
                x.Announcement.Body,
                x.CreatedAt,
                x.IsRead))
        .ToListAsync(ct);

    public async Task MarkReadAsync(
        int id,
        string userId,
        CancellationToken ct)
    {
        var item = await db.Notifications
            .SingleOrDefaultAsync(
                x => x.NotificationId == id && x.RecipientUserId == userId,
                ct);

        if (item is not null)
        {
            item.IsRead = true;
            await db.SaveChangesAsync(ct);
        }
    }

    public Task<int> CountUnreadAsync(
        string userId,
        CancellationToken ct) => db.Notifications
        .CountAsync(x => x.RecipientUserId == userId && !x.IsRead, ct);
}
