using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class AnnouncementService(SimsDbContext db) : IAnnouncementService
{
    public async Task<Result> PublishAsync(
        int channelId,
        string title,
        string body,
        string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result.Failure("REQUIRED", "Title is required.");
        }

        if (title.Length > 200)
        {
            return Result.Failure(
                "TITLE_TOO_LONG",
                "Title must be 200 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return Result.Failure("REQUIRED", "Body is required.");
        }

        if (body.Length > 4000)
        {
            return Result.Failure(
                "BODY_TOO_LONG",
                "Body must be 4000 characters or fewer.");
        }

        var channel = await db.AnnouncementChannels
            .SingleOrDefaultAsync(
                x => x.ChannelId == channelId,
                cancellationToken);

        if (channel is null)
        {
            return Result.Failure("CHANNEL_NOT_FOUND", "Channel was not found.");
        }

        var announcement = new Announcement
        {
            ChannelId = channelId,
            Title = title.Trim(),
            Body = body.Trim(),
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId
        };

        db.Announcements.Add(announcement);
        await db.SaveChangesAsync(cancellationToken);

        var recipients = await db.ChannelSubscriptions
            .AsNoTracking()
            .Where(x => x.ChannelId == channelId)
            .Select(x => x.ApplicationUserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var recipient in recipients)
        {
            db.Notifications.Add(
                new Notification
                {
                    RecipientUserId = recipient,
                    AnnouncementId = announcement.AnnouncementId,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<AnnouncementDto>> ListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken) => await db.Announcements
        .AsNoTracking()
        .OrderByDescending(x => x.CreatedAt)
        .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100))
        .Take(Math.Clamp(pageSize, 1, 100))
        .Select(
            x => new AnnouncementDto(
                x.AnnouncementId,
                x.Title,
                x.Body,
                x.Channel.Name,
                x.CreatedAt,
                x.CreatedByUserId))
        .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AnnouncementChannelDto>> ListChannelsAsync(
        string userId,
        CancellationToken cancellationToken) => await db.AnnouncementChannels
        .AsNoTracking()
        .OrderBy(x => x.Name)
        .Select(
            x => new AnnouncementChannelDto(
                x.ChannelId,
                x.Name,
                x.Subscriptions.Any(s => s.ApplicationUserId == userId)))
        .ToListAsync(cancellationToken);

    public async Task<Result> SubscribeAsync(
        int channelId,
        string userId,
        CancellationToken cancellationToken)
    {
        if (!await db.AnnouncementChannels.AnyAsync(
                x => x.ChannelId == channelId,
                cancellationToken))
        {
            return Result.Failure("CHANNEL_NOT_FOUND", "Channel was not found.");
        }

        if (!await db.ChannelSubscriptions.AnyAsync(
                x => x.ChannelId == channelId && x.ApplicationUserId == userId,
                cancellationToken))
        {
            db.ChannelSubscriptions.Add(
                new ChannelSubscription
                {
                    ChannelId = channelId,
                    ApplicationUserId = userId
                });

            await db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> UnsubscribeAsync(
        int channelId,
        string userId,
        CancellationToken cancellationToken)
    {
        var subscription = await db.ChannelSubscriptions
            .SingleOrDefaultAsync(
                x => x.ChannelId == channelId && x.ApplicationUserId == userId,
                cancellationToken);

        if (subscription is not null)
        {
            db.ChannelSubscriptions.Remove(subscription);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<IReadOnlyList<NotificationDto>> ListNotificationsAsync(
        string userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) => await db.Notifications
        .AsNoTracking()
        .Where(x => x.RecipientUserId == userId)
        .OrderByDescending(x => x.CreatedAt)
        .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100))
        .Take(Math.Clamp(pageSize, 1, 100))
        .Select(
            x => new NotificationDto(
                x.NotificationId,
                x.Announcement.Title,
                x.Announcement.Body,
                x.CreatedAt,
                x.IsRead))
        .ToListAsync(cancellationToken);

    public async Task<Result> MarkReadAsync(
        int notificationId,
        string userId,
        CancellationToken cancellationToken)
    {
        var notification = await db.Notifications
            .SingleOrDefaultAsync(
                x => x.NotificationId == notificationId && x.RecipientUserId == userId,
                cancellationToken);

        if (notification is null)
        {
            return Result.Failure(
                "NOTIFICATION_NOT_FOUND",
                "Notification was not found.");
        }

        notification.IsRead = true;
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
