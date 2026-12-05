using System.ComponentModel.DataAnnotations;

namespace XYZEvents.Application.DTOs.Events;

public class CreateEventRequestDto
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public Guid CategoryId { get; set; }

    [Required, MaxLength(300)]
    public string Location { get; set; } = string.Empty;

    [MaxLength(200)]
    public string VenueName { get; set; } = string.Empty;

    [Url, MaxLength(500)]
    public string? BannerImageUrl { get; set; }

    [Required]
    public DateTime EventDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    [Required]
    public DateTime RegistrationStartDate { get; set; }

    [Required]
    public DateTime RegistrationEndDate { get; set; }

    [Range(0, 1000000)]
    public decimal TicketPrice { get; set; }

    [Range(1, 1000000)]
    public int TotalCapacity { get; set; }
}
