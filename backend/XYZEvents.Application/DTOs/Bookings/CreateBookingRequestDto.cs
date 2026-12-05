using System.ComponentModel.DataAnnotations;

namespace XYZEvents.Application.DTOs.Bookings;

public class CreateBookingRequestDto
{
    [Required]
    public Guid EventId { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}
