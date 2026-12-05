using XYZEvents.Domain.Common;
using XYZEvents.Domain.Enums;

namespace XYZEvents.Domain.Entities;

public class Booking : BaseEntity
{
    public string BookingReference { get; set; } = string.Empty;
    public int TicketQuantity { get; set; } = 1;
    public decimal TotalAmount { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public DateTime BookingDate { get; set; } = DateTime.UtcNow;
    public DateTime? CancellationDate { get; set; }
    public string? Notes { get; set; }

    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public Guid ParticipantId { get; set; }
    public ApplicationUser Participant { get; set; } = null!;

    public EventAttendance? Attendance { get; set; }
}
