using Microsoft.EntityFrameworkCore;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;
using XYZEvents.Domain.Exceptions;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Infrastructure.Services;

public sealed class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;

    public NotificationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task NotifyEventCancelledAsync(
        Guid eventId,
        string eventTitle,
        CancellationToken cancellationToken = default)
    {
        var participantIds = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.EventId == eventId &&
                        (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Waitlisted))
            .Select(b => b.ParticipantId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (participantIds.Count == 0) return;

        var utcNow = DateTime.UtcNow;
        var notifications = participantIds.Select(pid => new Notification
        {
            Id = Guid.NewGuid(),
            UserId = pid,
            EventId = eventId,
            Title = "Event Cancelled",
            Message = $"The event '{eventTitle}' has been cancelled by the organiser.",
            Type = NotificationType.EventUpdate,
            IsRead = false,
            CreatedAt = utcNow
        });

        await _context.Notifications.AddRangeAsync(notifications, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SendEventRemindersAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new KeyNotFoundException("Event not found.");

        if (!isSuperAdmin && eventEntity.OrganizerId != currentUserId)
        {
            throw new ForbiddenException("You can only send reminders for events you created.");
        }

        if (eventEntity.Status != EventStatus.Published)
        {
            throw new InvalidOperationException("Reminders can only be sent for published events.");
        }

        var confirmedParticipantIds = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed)
            .Select(b => b.ParticipantId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (confirmedParticipantIds.Count == 0) return 0;

        var utcNow = DateTime.UtcNow;
        var notifications = confirmedParticipantIds.Select(pid => new Notification
        {
            Id = Guid.NewGuid(),
            UserId = pid,
            EventId = eventId,
            Title = "Event Reminder",
            Message = $"Reminder: '{eventEntity.Title}' is scheduled on {eventEntity.EventDate:dd MMM yyyy} at {eventEntity.StartTime:hh\\:mm}.",
            Type = NotificationType.EventReminder,
            IsRead = false,
            CreatedAt = utcNow
        }).ToList();

        await _context.Notifications.AddRangeAsync(notifications, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return notifications.Count;
    }
}
