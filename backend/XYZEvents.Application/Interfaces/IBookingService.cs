using XYZEvents.Application.DTOs.Bookings;

namespace XYZEvents.Application.Interfaces;

public interface IBookingService
{
    Task<BookingResponseDto> CreateBookingAsync(
        CreateBookingRequestDto request,
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task<BookingResponseDto> CancelBookingAsync(
        Guid bookingId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingResponseDto>> GetMyBookingsAsync(
        Guid participantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingResponseDto>> GetAllBookingsAsync(
        CancellationToken cancellationToken = default);

    Task<BookingResponseDto> GetBookingByIdAsync(
        Guid bookingId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingResponseDto>> GetEventParticipantsAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<BookingResponseDto> MarkAttendanceAsync(
        Guid bookingId,
        MarkAttendanceRequestDto request,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);
}
