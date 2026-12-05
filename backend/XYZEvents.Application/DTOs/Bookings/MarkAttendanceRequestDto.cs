using System.ComponentModel.DataAnnotations;

namespace XYZEvents.Application.DTOs.Bookings;

public class MarkAttendanceRequestDto
{
    [Required]
    public bool Attended { get; set; }
}
