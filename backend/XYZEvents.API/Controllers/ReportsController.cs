using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XYZEvents.Domain.Common;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private const string EventManagersRoles = $"{RoleNames.SuperAdmin},{RoleNames.EventOrganiser}";
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    [Authorize(Roles = EventManagersRoles)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var userId = GetUserId();

        var eventsQuery = _context.Events.AsNoTracking().Include(e => e.Category).AsQueryable();
        if (!isSuperAdmin) eventsQuery = eventsQuery.Where(e => e.OrganizerId == userId);

        var events = await eventsQuery.ToListAsync(cancellationToken);
        var eventIds = events.Select(e => e.Id).ToList();
        var bookings = await _context.Bookings.AsNoTracking().Where(b => eventIds.Contains(b.EventId)).ToListAsync(cancellationToken);
        var totalUsers = isSuperAdmin ? await _context.Users.CountAsync(cancellationToken) : 0;

        return Ok(new
        {
            totalUsers,
            totalEvents = events.Count,
            publishedEvents = events.Count(e => e.Status == EventStatus.Published),
            draftEvents = events.Count(e => e.Status == EventStatus.Draft),
            cancelledEvents = events.Count(e => e.Status == EventStatus.Cancelled),
            totalBookings = bookings.Count,
            confirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed),
            waitlistedBookings = bookings.Count(b => b.Status == BookingStatus.Waitlisted),
            cancelledBookings = bookings.Count(b => b.Status == BookingStatus.Cancelled),
            attendedBookings = bookings.Count(b => b.Status == BookingStatus.Attended),
            noShowBookings = bookings.Count(b => b.Status == BookingStatus.NoShow),
            eventsByCategory = BuildCategoryChart(events),
            bookingsByStatus = BuildStatusChart(bookings),
            eventUtilization = BuildUtilizationChart(events, bookings)
        });
    }

    [HttpGet("admin-dashboard")]
    [Authorize(Roles = RoleNames.SuperAdmin)]
    public async Task<IActionResult> GetAdminDashboard(CancellationToken cancellationToken)
    {
        var users = await _context.Users.AsNoTracking().ToListAsync(cancellationToken);
        var events = await _context.Events.AsNoTracking().Include(e => e.Category).ToListAsync(cancellationToken);
        var bookings = await _context.Bookings.AsNoTracking().Include(b => b.Event).Include(b => b.Participant).ToListAsync(cancellationToken);

        var recentBookings = bookings
            .OrderByDescending(b => b.CreatedAt)
            .Take(6)
            .Select(b => new
            {
                id = b.Id,
                type = "Booking",
                description = $"{b.Participant?.FirstName} {b.Participant?.LastName} ({b.Status}) — {b.Event?.Title}",
                reference = b.BookingReference,
                timestamp = b.CreatedAt
            });

        var recentEvents = events
            .OrderByDescending(e => e.CreatedAt)
            .Take(4)
            .Select(e => new
            {
                id = e.Id,
                type = "Event",
                description = $"Event '{e.Title}' ({e.Status})",
                reference = e.Location,
                timestamp = e.CreatedAt
            });

        var recentActivities = recentBookings
            .Concat(recentEvents)
            .OrderByDescending(x => x.timestamp)
            .Take(8)
            .ToList();

        return Ok(new
        {
            totalUsers = users.Count,
            totalParticipants = users.Count(u => u.Role == UserRole.Participant),
            totalOrganisers = users.Count(u => u.Role == UserRole.EventOrganiser),
            totalEvents = events.Count,
            publishedEvents = events.Count(e => e.Status == EventStatus.Published),
            cancelledEvents = events.Count(e => e.Status == EventStatus.Cancelled),
            totalBookings = bookings.Count,
            confirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed),
            waitlistedBookings = bookings.Count(b => b.Status == BookingStatus.Waitlisted),
            recentActivities,
            eventsByCategory = BuildCategoryChart(events),
            monthlyEventTrends = BuildMonthlyEventTrends(events),
            bookingTrends = BuildBookingTrends(bookings),
            bookingStatusDistribution = BuildStatusChart(bookings),
            attendanceStats = BuildAttendanceStats(bookings)
        });
    }

    [HttpGet("organiser-dashboard")]
    [Authorize(Roles = EventManagersRoles)]
    public async Task<IActionResult> GetOrganiserDashboard(CancellationToken cancellationToken)
    {
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var userId = GetUserId();
        var today = DateTime.UtcNow.Date;

        var eventsQuery = _context.Events.AsNoTracking().Include(e => e.Category).AsQueryable();
        if (!isSuperAdmin) eventsQuery = eventsQuery.Where(e => e.OrganizerId == userId);

        var events = await eventsQuery.ToListAsync(cancellationToken);
        var eventIds = events.Select(e => e.Id).ToList();
        var bookings = await _context.Bookings.AsNoTracking().Where(b => eventIds.Contains(b.EventId)).ToListAsync(cancellationToken);

        var occupiedSeats = bookings.Count(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended);
        var totalCapacity = events.Where(e => e.Status == EventStatus.Published).Sum(e => e.TotalCapacity);
        var publishedOccupied = bookings.Count(b =>
            events.Any(e => e.Id == b.EventId && e.Status == EventStatus.Published) &&
            (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended));
        var availableSeats = Math.Max(0, totalCapacity - publishedOccupied);

        var attendedCount = bookings.Count(b => b.Status == BookingStatus.Attended);
        var noShowCount = bookings.Count(b => b.Status == BookingStatus.NoShow);
        var confirmedCount = bookings.Count(b => b.Status == BookingStatus.Confirmed);

        return Ok(new
        {
            totalEventsCreated = events.Count,
            upcomingEvents = events.Count(e => e.Status == EventStatus.Published && e.EventDate >= today),
            publishedEvents = events.Count(e => e.Status == EventStatus.Published),
            totalRegistrations = occupiedSeats,
            availableSeats,
            waitlistedParticipants = bookings.Count(b => b.Status == BookingStatus.Waitlisted),
            attendedCount,
            noShowCount,
            confirmedCount,
            eventsByCategory = BuildCategoryChart(events),
            monthlyEventTrends = BuildMonthlyEventTrends(events),
            bookingTrends = BuildBookingTrends(bookings),
            bookingStatusDistribution = BuildStatusChart(bookings),
            attendanceStats = BuildAttendanceStats(bookings),
            eventUtilization = BuildUtilizationChart(events, bookings)
        });
    }

    [HttpGet("participant-dashboard")]
    public async Task<IActionResult> GetParticipantDashboard(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var today = DateTime.UtcNow.Date;

        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Where(b => b.ParticipantId == userId)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync(cancellationToken);

        var notifications = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .ToListAsync(cancellationToken);

        var upcomingBooked = bookings
            .Where(b => (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Waitlisted) &&
                        b.Event is not null && b.Event.EventDate >= today)
            .Select(b => new
            {
                bookingId = b.Id,
                eventId = b.EventId,
                eventTitle = b.Event!.Title,
                eventDate = b.Event.EventDate,
                location = b.Event.Location,
                bookingReference = b.BookingReference,
                status = b.Status.ToString()
            })
            .ToList();

        var recentActivity = bookings
            .Take(6)
            .Select(b => new
            {
                id = b.Id,
                bookingReference = b.BookingReference,
                eventTitle = b.Event?.Title ?? string.Empty,
                status = b.Status.ToString(),
                timestamp = b.UpdatedAt ?? b.BookingDate
            })
            .ToList();

        return Ok(new
        {
            upcomingBookedEvents = upcomingBooked.Count,
            upcomingEvents = upcomingBooked,
            totalBookings = bookings.Count,
            confirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed),
            waitlistedBookings = bookings.Count(b => b.Status == BookingStatus.Waitlisted),
            cancelledBookings = bookings.Count(b => b.Status == BookingStatus.Cancelled),
            unreadNotifications = notifications.Count(n => !n.IsRead),
            recentActivity
        });
    }

    [HttpGet("detailed")]
    [Authorize(Roles = EventManagersRoles)]
    public async Task<IActionResult> GetDetailedReport(
        [FromQuery] string reportType = "participants",
        [FromQuery] Guid? eventId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var userId = GetUserId();

        var eventsQuery = _context.Events.AsNoTracking().Include(e => e.Category).AsQueryable();
        if (!isSuperAdmin) eventsQuery = eventsQuery.Where(e => e.OrganizerId == userId);
        if (eventId.HasValue) eventsQuery = eventsQuery.Where(e => e.Id == eventId.Value);
        if (fromDate.HasValue) eventsQuery = eventsQuery.Where(e => e.EventDate >= fromDate.Value.Date);
        if (toDate.HasValue) eventsQuery = eventsQuery.Where(e => e.EventDate <= toDate.Value.Date);

        var events = await eventsQuery.OrderBy(e => e.EventDate).ToListAsync(cancellationToken);
        var eventIds = events.Select(e => e.Id).ToList();

        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .Include(b => b.Attendance)
            .Where(b => eventIds.Contains(b.EventId))
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync(cancellationToken);

        return reportType.Trim().ToLowerInvariant() switch
        {
            "bookings" => Ok(bookings.Select(b => new
            {
                bookingReference = b.BookingReference,
                eventTitle = b.Event?.Title ?? string.Empty,
                eventDate = b.Event?.EventDate,
                participantName = $"{b.Participant?.FirstName} {b.Participant?.LastName}".Trim(),
                participantEmail = b.Participant?.Email ?? string.Empty,
                status = b.Status.ToString(),
                bookingDate = b.BookingDate,
                cancellationDate = b.CancellationDate,
                totalAmount = b.TotalAmount
            })),
            "attendance" => Ok(bookings
                .Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.Attended or BookingStatus.NoShow)
                .Select(b => new
                {
                    bookingReference = b.BookingReference,
                    eventTitle = b.Event?.Title ?? string.Empty,
                    eventDate = b.Event?.EventDate,
                    participantName = $"{b.Participant?.FirstName} {b.Participant?.LastName}".Trim(),
                    participantEmail = b.Participant?.Email ?? string.Empty,
                    status = b.Status.ToString(),
                    checkedInAt = b.Attendance?.CheckedInAt
                })),
            _ => Ok(events.Select(e =>
            {
                var evBookings = bookings.Where(b => b.EventId == e.Id).ToList();
                var confirmed = evBookings.Count(b => b.Status == BookingStatus.Confirmed);
                var attended = evBookings.Count(b => b.Status == BookingStatus.Attended);
                return new
                {
                    eventId = e.Id,
                    eventTitle = e.Title,
                    categoryName = e.Category?.Name ?? string.Empty,
                    eventDate = e.EventDate,
                    eventStatus = e.Status.ToString(),
                    totalCapacity = e.TotalCapacity,
                    confirmed,
                    waitlisted = evBookings.Count(b => b.Status == BookingStatus.Waitlisted),
                    cancelled = evBookings.Count(b => b.Status == BookingStatus.Cancelled),
                    attended,
                    noShow = evBookings.Count(b => b.Status == BookingStatus.NoShow),
                    availableSeats = Math.Max(0, e.TotalCapacity - (confirmed + attended))
                };
            }))
        };
    }

    [HttpGet("export-csv")]
    [Authorize(Roles = EventManagersRoles)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string reportType = "participants",
        [FromQuery] Guid? eventId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var userId = GetUserId();

        var eventsQuery = _context.Events.AsNoTracking().Include(e => e.Category).AsQueryable();
        if (!isSuperAdmin) eventsQuery = eventsQuery.Where(e => e.OrganizerId == userId);
        if (eventId.HasValue) eventsQuery = eventsQuery.Where(e => e.Id == eventId.Value);
        if (fromDate.HasValue) eventsQuery = eventsQuery.Where(e => e.EventDate >= fromDate.Value.Date);
        if (toDate.HasValue) eventsQuery = eventsQuery.Where(e => e.EventDate <= toDate.Value.Date);

        var events = await eventsQuery.OrderBy(e => e.EventDate).ToListAsync(cancellationToken);
        var eventIds = events.Select(e => e.Id).ToList();
        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .Include(b => b.Attendance)
            .Where(b => eventIds.Contains(b.EventId))
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        var normalizedType = reportType.Trim().ToLowerInvariant();

        if (normalizedType == "bookings")
        {
            sb.AppendLine("BookingReference,EventTitle,EventDate,ParticipantName,ParticipantEmail,Status,BookingDate,CancellationDate,TotalAmount");
            foreach (var b in bookings)
            {
                var pName = $"{b.Participant?.FirstName} {b.Participant?.LastName}".Trim();
                sb.AppendLine($"{Csv(b.BookingReference)},{Csv(b.Event?.Title)},{b.Event?.EventDate:yyyy-MM-dd},{Csv(pName)},{Csv(b.Participant?.Email)},{b.Status},{b.BookingDate:O},{b.CancellationDate:O},{b.TotalAmount}");
            }
        }
        else if (normalizedType == "attendance")
        {
            sb.AppendLine("BookingReference,EventTitle,EventDate,ParticipantName,ParticipantEmail,Status,CheckedInAt");
            foreach (var b in bookings.Where(x => x.Status is BookingStatus.Confirmed or BookingStatus.Attended or BookingStatus.NoShow))
            {
                var pName = $"{b.Participant?.FirstName} {b.Participant?.LastName}".Trim();
                sb.AppendLine($"{Csv(b.BookingReference)},{Csv(b.Event?.Title)},{b.Event?.EventDate:yyyy-MM-dd},{Csv(pName)},{Csv(b.Participant?.Email)},{b.Status},{b.Attendance?.CheckedInAt:O}");
            }
        }
        else
        {
            sb.AppendLine("EventTitle,Category,EventDate,Status,TotalCapacity,Confirmed,Waitlisted,Cancelled,Attended,NoShow,AvailableSeats");
            foreach (var e in events)
            {
                var evB = bookings.Where(b => b.EventId == e.Id).ToList();
                var confirmed = evB.Count(b => b.Status == BookingStatus.Confirmed);
                var attended = evB.Count(b => b.Status == BookingStatus.Attended);
                var available = Math.Max(0, e.TotalCapacity - (confirmed + attended));
                sb.AppendLine($"{Csv(e.Title)},{Csv(e.Category?.Name)},{e.EventDate:yyyy-MM-dd},{e.Status},{e.TotalCapacity},{confirmed},{evB.Count(b => b.Status == BookingStatus.Waitlisted)},{evB.Count(b => b.Status == BookingStatus.Cancelled)},{attended},{evB.Count(b => b.Status == BookingStatus.NoShow)},{available}");
            }
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"xyz-events-{normalizedType}-report.csv");
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private static object BuildCategoryChart(List<Event> events) =>
        events.GroupBy(e => e.Category?.Name ?? "Uncategorized")
            .Select(g => new { name = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count)
            .ToList();

    private static object BuildStatusChart(List<Booking> bookings) =>
        Enum.GetValues<BookingStatus>()
            .Select(s => new { name = s.ToString(), count = bookings.Count(b => b.Status == s) })
            .ToList();

    private static object BuildMonthlyEventTrends(List<Event> events) =>
        events.GroupBy(e => new { e.EventDate.Year, e.EventDate.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new
            {
                month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                count = g.Count()
            })
            .ToList();

    private static object BuildBookingTrends(List<Booking> bookings) =>
        bookings.GroupBy(b => new { b.BookingDate.Year, b.BookingDate.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new
            {
                month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                confirmed = g.Count(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended),
                waitlisted = g.Count(b => b.Status == BookingStatus.Waitlisted),
                cancelled = g.Count(b => b.Status == BookingStatus.Cancelled)
            })
            .ToList();

    private static object BuildAttendanceStats(List<Booking> bookings) =>
        new[]
        {
            new { name = "Attended", count = bookings.Count(b => b.Status == BookingStatus.Attended) },
            new { name = "NoShow", count = bookings.Count(b => b.Status == BookingStatus.NoShow) },
            new { name = "PendingCheckIn", count = bookings.Count(b => b.Status == BookingStatus.Confirmed) }
        };

    private static object BuildUtilizationChart(List<Event> events, List<Booking> bookings) =>
        events.OrderByDescending(e => e.EventDate)
            .Take(8)
            .Select(e =>
            {
                var confirmed = bookings.Count(b =>
                    b.EventId == e.Id &&
                    (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended));
                var waitlisted = bookings.Count(b => b.EventId == e.Id && b.Status == BookingStatus.Waitlisted);
                return new
                {
                    title = e.Title.Length > 22 ? e.Title[..22] + "…" : e.Title,
                    confirmed,
                    waitlisted,
                    capacity = e.TotalCapacity
                };
            })
            .ToList();
}
