using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using XYZEvents.Application.DTOs.Bookings;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;
using XYZEvents.Domain.Exceptions;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Infrastructure.Services;

public sealed class BookingService : IBookingService
{
    private readonly ApplicationDbContext _context;
    private readonly IBookingLockProvider _lockProvider;

    public BookingService(
        ApplicationDbContext context,
        IBookingLockProvider lockProvider)
    {
        _context = context;
        _lockProvider = lockProvider;
    }

    public async Task<BookingResponseDto> CreateBookingAsync(
        CreateBookingRequestDto request,
        Guid participantId,
        CancellationToken cancellationToken = default)
    {
        using var eventLock = await _lockProvider.AcquireEventLockAsync(request.EventId, cancellationToken);

        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        }

        try
        {
            var eventEntity = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == request.EventId, cancellationToken)
                ?? throw new KeyNotFoundException("Event not found.");

            var utcNow = DateTime.UtcNow;

            if (eventEntity.Status != EventStatus.Published)
            {
                throw new InvalidOperationException("Only published events can accept bookings.");
            }

            if (eventEntity.GetEventEndDateTimeUtc() <= utcNow)
            {
                throw new ArgumentException("Past events cannot accept new registrations.");
            }

            if (utcNow < eventEntity.RegistrationStartDate || utcNow > eventEntity.RegistrationEndDate)
            {
                throw new ArgumentException("Registration window is not currently open for this event.");
            }

            var hasActiveBooking = await _context.Bookings.AnyAsync(
                b => b.EventId == request.EventId &&
                     b.ParticipantId == participantId &&
                     (b.Status == BookingStatus.Confirmed ||
                      b.Status == BookingStatus.Waitlisted ||
                      b.Status == BookingStatus.Attended),
                cancellationToken);

            if (hasActiveBooking)
            {
                throw new InvalidOperationException("You already have an active registration for this event.");
            }

            var occupiedSeats = await _context.Bookings
                .Where(b => b.EventId == request.EventId &&
                            (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended))
                .SumAsync(b => (int?)b.TicketQuantity, cancellationToken) ?? 0;

            var status = occupiedSeats < eventEntity.TotalCapacity
                ? BookingStatus.Confirmed
                : BookingStatus.Waitlisted;

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                EventId = eventEntity.Id,
                ParticipantId = participantId,
                BookingReference = GenerateBookingReference(utcNow),
                TicketQuantity = 1,
                TotalAmount = eventEntity.TicketPrice,
                Status = status,
                BookingDate = utcNow,
                Notes = request.Notes?.Trim(),
                CreatedAt = utcNow
            };

            await _context.Bookings.AddAsync(booking, cancellationToken);

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = participantId,
                EventId = eventEntity.Id,
                Title = status == BookingStatus.Confirmed
                    ? "Booking Confirmed"
                    : "Added to Waitlist",
                Message = status == BookingStatus.Confirmed
                    ? $"Your booking ({booking.BookingReference}) for '{eventEntity.Title}' is confirmed."
                    : $"'{eventEntity.Title}' is currently full. You have been added to the waitlist ({booking.BookingReference}).",
                Type = status == BookingStatus.Confirmed
                    ? NotificationType.BookingConfirmation
                    : NotificationType.SystemAlert,
                IsRead = false,
                CreatedAt = utcNow
            };

            await _context.Notifications.AddAsync(notification, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            var created = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .Include(b => b.Participant)
                .FirstAsync(b => b.Id == booking.Id, cancellationToken);

            return MapToDto(created);
        }
        catch (DbUpdateException ex)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw new InvalidOperationException("Duplicate or conflicting booking detected.", ex);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<BookingResponseDto> CancelBookingAsync(
        Guid bookingId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var bookingMeta = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => new { b.EventId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Booking not found.");

        using var eventLock = await _lockProvider.AcquireEventLockAsync(bookingMeta.EventId, cancellationToken);

        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        }

        try
        {
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Participant)
                .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
                ?? throw new KeyNotFoundException("Booking not found.");

            if (!isSuperAdmin && booking.ParticipantId != currentUserId)
            {
                throw new ForbiddenException("You do not have permission to cancel this booking.");
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                throw new InvalidOperationException("Booking is already cancelled.");
            }

            if (booking.Status == BookingStatus.Attended)
            {
                throw new InvalidOperationException("Attended bookings cannot be cancelled.");
            }

            var utcNow = DateTime.UtcNow;
            var wasConfirmed = booking.Status == BookingStatus.Confirmed;

            booking.Status = BookingStatus.Cancelled;
            booking.CancellationDate = utcNow;
            booking.UpdatedAt = utcNow;

            await _context.Notifications.AddAsync(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = booking.ParticipantId,
                EventId = booking.EventId,
                Title = "Booking Cancelled",
                Message = $"Your booking ({booking.BookingReference}) for '{booking.Event.Title}' has been cancelled.",
                Type = NotificationType.BookingCancellation,
                IsRead = false,
                CreatedAt = utcNow
            }, cancellationToken);

            // FIFO Waitlist Promotion when a Confirmed seat is freed
            if (wasConfirmed &&
                booking.Event.Status == EventStatus.Published &&
                booking.Event.GetEventEndDateTimeUtc() > utcNow)
            {
                var nextWaitlisted = await _context.Bookings
                    .Where(b => b.EventId == booking.EventId && b.Status == BookingStatus.Waitlisted)
                    .OrderBy(b => b.BookingDate)
                    .ThenBy(b => b.CreatedAt)
                    .ThenBy(b => b.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (nextWaitlisted is not null)
                {
                    nextWaitlisted.Status = BookingStatus.Confirmed;
                    nextWaitlisted.UpdatedAt = utcNow;

                    await _context.Notifications.AddAsync(new Notification
                    {
                        Id = Guid.NewGuid(),
                        UserId = nextWaitlisted.ParticipantId,
                        EventId = booking.EventId,
                        Title = "Waitlist Promoted — Booking Confirmed",
                        Message = $"A seat opened up! Your waitlisted booking ({nextWaitlisted.BookingReference}) for '{booking.Event.Title}' is now confirmed.",
                        Type = NotificationType.BookingConfirmation,
                        IsRead = false,
                        CreatedAt = utcNow
                    }, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return MapToDto(booking);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<BookingResponseDto>> GetMyBookingsAsync(
        Guid participantId,
        CancellationToken cancellationToken = default)
    {
        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .Where(b => b.ParticipantId == participantId)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync(cancellationToken);

        return bookings.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<BookingResponseDto>> GetAllBookingsAsync(
        CancellationToken cancellationToken = default)
    {
        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync(cancellationToken);

        return bookings.Select(MapToDto).ToList();
    }

    public async Task<BookingResponseDto> GetBookingByIdAsync(
        Guid bookingId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (!isSuperAdmin &&
            booking.ParticipantId != currentUserId &&
            booking.Event.OrganizerId != currentUserId)
        {
            throw new ForbiddenException("You do not have permission to view this booking.");
        }

        return MapToDto(booking);
    }

    public async Task<IReadOnlyList<BookingResponseDto>> GetEventParticipantsAsync(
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
            throw new ForbiddenException("You can only view participants for events you created.");
        }

        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .Where(b => b.EventId == eventId)
            .OrderBy(b => b.BookingDate)
            .ToListAsync(cancellationToken);

        return bookings.Select(MapToDto).ToList();
    }

    public async Task<BookingResponseDto> MarkAttendanceAsync(
        Guid bookingId,
        MarkAttendanceRequestDto request,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings
            .Include(b => b.Event)
            .Include(b => b.Participant)
            .Include(b => b.Attendance)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (!isSuperAdmin && booking.Event.OrganizerId != currentUserId)
        {
            throw new ForbiddenException("You can only mark attendance for events you created.");
        }

        if (booking.Status is BookingStatus.Cancelled or BookingStatus.Waitlisted)
        {
            throw new InvalidOperationException("Attendance can only be marked for confirmed bookings.");
        }

        var utcNow = DateTime.UtcNow;
        booking.Status = request.Attended ? BookingStatus.Attended : BookingStatus.NoShow;
        booking.UpdatedAt = utcNow;

        if (request.Attended)
        {
            if (booking.Attendance is null)
            {
                await _context.EventAttendances.AddAsync(new EventAttendance
                {
                    Id = Guid.NewGuid(),
                    EventId = booking.EventId,
                    UserId = booking.ParticipantId,
                    BookingId = booking.Id,
                    CheckInCode = $"CHK-{booking.BookingReference}",
                    IsCheckedIn = true,
                    CheckedInAt = utcNow,
                    VerifiedByUserId = currentUserId,
                    CreatedAt = utcNow
                }, cancellationToken);
            }
            else
            {
                booking.Attendance.IsCheckedIn = true;
                booking.Attendance.CheckedInAt = utcNow;
                booking.Attendance.VerifiedByUserId = currentUserId;
                booking.Attendance.UpdatedAt = utcNow;
            }
        }
        else if (booking.Attendance is not null)
        {
            booking.Attendance.IsCheckedIn = false;
            booking.Attendance.CheckedInAt = null;
            booking.Attendance.VerifiedByUserId = currentUserId;
            booking.Attendance.UpdatedAt = utcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(booking);
    }

    private static string GenerateBookingReference(DateTime utcNow)
    {
        return $"XYZ-{utcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
    }

    private static BookingResponseDto MapToDto(Booking booking)
    {
        var participantName = booking.Participant is null
            ? string.Empty
            : $"{booking.Participant.FirstName} {booking.Participant.LastName}".Trim();

        return new BookingResponseDto
        {
            BookingId = booking.Id,
            EventId = booking.EventId,
            EventTitle = booking.Event?.Title ?? string.Empty,
            EventDate = booking.Event?.EventDate ?? default,
            StartTime = booking.Event?.StartTime ?? default,
            EndTime = booking.Event?.EndTime ?? default,
            Location = booking.Event?.Location ?? string.Empty,
            ParticipantId = booking.ParticipantId,
            ParticipantName = participantName,
            ParticipantEmail = booking.Participant?.Email ?? string.Empty,
            BookingReference = booking.BookingReference,
            BookingDate = booking.BookingDate,
            BookingStatus = booking.Status,
            BookingStatusName = booking.Status.ToString(),
            CancellationDate = booking.CancellationDate,
            TotalAmount = booking.TotalAmount,
            CreatedAt = booking.CreatedAt
        };
    }
}
