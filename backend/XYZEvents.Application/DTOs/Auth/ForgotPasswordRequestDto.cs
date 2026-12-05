using System.ComponentModel.DataAnnotations;

namespace XYZEvents.Application.DTOs.Auth;

public class ForgotPasswordRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
