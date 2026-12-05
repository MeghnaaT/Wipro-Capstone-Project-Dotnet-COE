using XYZEvents.Domain.Enums;

namespace XYZEvents.Application.DTOs.Bookings;

public class BookingResponseDto
{
    public Guid BookingId { get; set; }
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Location { get; set; } = string.Empty;
    public Guid ParticipantId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string BookingReference { get; set; } = string.Empty;
    public DateTime BookingDate { get; set; }
    public BookingStatus BookingStatus { get; set; }
    public string BookingStatusName { get; set; } = string.Empty;
    public DateTime? CancellationDate { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}
