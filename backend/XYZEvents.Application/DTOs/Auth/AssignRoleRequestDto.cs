using System.ComponentModel.DataAnnotations;

namespace XYZEvents.Application.DTOs.Auth;

public class AssignRoleRequestDto
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
