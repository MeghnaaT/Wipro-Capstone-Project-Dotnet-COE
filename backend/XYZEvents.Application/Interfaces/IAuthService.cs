using XYZEvents.Application.DTOs.Auth;

namespace XYZEvents.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request, CancellationToken cancellationToken = default);
    Task<string?> GeneratePasswordResetTokenAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserProfileDto>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task<UserProfileDto> AssignRoleAsync(Guid targetUserId, AssignRoleRequestDto request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> SetUserActiveStatusAsync(Guid targetUserId, bool isActive, CancellationToken cancellationToken = default);
}
