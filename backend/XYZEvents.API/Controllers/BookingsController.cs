using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XYZEvents.Application.DTOs.Bookings;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Common;

namespace XYZEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private const string EventManagersRoles = $"{RoleNames.SuperAdmin},{RoleNames.EventOrganiser}";
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Participant)]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> CreateBooking(
        [FromBody] CreateBookingRequestDto request,
        CancellationToken cancellationToken)
    {
        var participantId = GetRequiredUserId();
        var booking = await _bookingService.CreateBookingAsync(request, participantId, cancellationToken);
        return CreatedAtAction(nameof(GetBookingById), new { id = booking.BookingId }, booking);
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<BookingResponseDto>>> GetMyBookings(CancellationToken cancellationToken)
    {
        var participantId = GetRequiredUserId();
        var bookings = await _bookingService.GetMyBookingsAsync(participantId, cancellationToken);
        return Ok(bookings);
    }

    [HttpGet("all")]
    [Authorize(Roles = RoleNames.SuperAdmin)]
    [ProducesResponseType(typeof(IReadOnlyList<BookingResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingResponseDto>>> GetAllBookings(CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetAllBookingsAsync(cancellationToken);
        return Ok(bookings);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingResponseDto>> GetBookingById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var booking = await _bookingService.GetBookingByIdAsync(id, userId, isSuperAdmin, cancellationToken);
        return Ok(booking);
    }

    [HttpPatch("{id:guid}/cancel")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> CancelBooking(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var booking = await _bookingService.CancelBookingAsync(id, userId, isSuperAdmin, cancellationToken);
        return Ok(booking);
    }

    [HttpGet("event/{eventId:guid}/participants")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(IReadOnlyList<BookingResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BookingResponseDto>>> GetEventParticipants(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var participants = await _bookingService.GetEventParticipantsAsync(eventId, userId, isSuperAdmin, cancellationToken);
        return Ok(participants);
    }

    [HttpPatch("{id:guid}/attendance")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> MarkAttendance(
        Guid id,
        [FromBody] MarkAttendanceRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var updated = await _bookingService.MarkAttendanceAsync(id, request, userId, isSuperAdmin, cancellationToken);
        return Ok(updated);
    }

    private Guid GetRequiredUserId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user identity claim.");
        }
        return userId;
    }
}
