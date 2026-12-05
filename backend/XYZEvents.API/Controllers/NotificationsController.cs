using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Common;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    public NotificationsController(
        ApplicationDbContext context,
        INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyNotifications(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var items = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new
            {
                notificationId = n.Id,
                n.Title,
                n.Message,
                type = n.Type.ToString(),
                n.IsRead,
                n.EventId,
                n.CreatedAt,
                n.ReadAt
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);

        if (notification is null)
        {
            return NotFound();
        }

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(new { notificationId = notification.Id, notification.IsRead });
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var unread = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(new { updatedCount = unread.Count });
    }

    [HttpPost("send-reminders/{eventId:guid}")]
    [Authorize(Roles = $"{RoleNames.SuperAdmin},{RoleNames.EventOrganiser}")]
    public async Task<IActionResult> SendEventReminders(Guid eventId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var sentCount = await _notificationService.SendEventRemindersAsync(eventId, userId, isSuperAdmin, cancellationToken);
        return Ok(new { sentCount });
    }

    private Guid GetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedAccessException("Invalid user identity claim.");
    }
}
