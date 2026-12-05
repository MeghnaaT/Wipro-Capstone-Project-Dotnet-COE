using System.ComponentModel.DataAnnotations;

namespace XYZEvents.Application.DTOs.Auth;

public class UpdateProfileRequestDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Phone, MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Url, MaxLength(500)]
    public string? ProfileImageUrl { get; set; }
}
