using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using XYZEvents.Application.DTOs.Auth;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Common;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;

namespace XYZEvents.Infrastructure.Identity;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Role = UserRole.Participant,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            throw new ArgumentException(errors);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Participant);
        if (!roleResult.Succeeded)
        {
            var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign default role: {errors}");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(user, roles);

        return new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = MapToProfileDto(user, roles.FirstOrDefault() ?? RoleNames.Participant)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            throw new UnauthorizedAccessException("Account is temporarily locked due to multiple failed login attempts.");
        }

        var isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!isPasswordValid)
        {
            await _userManager.AccessFailedAsync(user);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(user, roles);

        return new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = MapToProfileDto(user, roles.FirstOrDefault() ?? MapRoleEnumToName(user.Role))
        };
    }

    public async Task<UserProfileDto> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles.FirstOrDefault() ?? MapRoleEnumToName(user.Role));
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.ProfileImageUrl = request.ProfileImageUrl?.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = string.Join("; ", updateResult.Errors.Select(e => e.Description));
            throw new ArgumentException(errors);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles.FirstOrDefault() ?? MapRoleEnumToName(user.Role));
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(
        ForgotPasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail)
            ?? throw new ArgumentException("Invalid password reset request.");

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new ArgumentException(errors);
        }
    }

    public async Task<IReadOnlyList<UserProfileDto>> GetAllUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .OrderBy(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = new List<UserProfileDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(MapToProfileDto(user, roles.FirstOrDefault() ?? MapRoleEnumToName(user.Role)));
        }

        return result;
    }

    public async Task<UserProfileDto> AssignRoleAsync(
        Guid targetUserId,
        AssignRoleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!RoleNames.All.Contains(request.Role))
        {
            throw new ArgumentException($"Invalid role '{request.Role}'. Allowed roles: {string.Join(", ", RoleNames.All)}.");
        }

        var user = await _userManager.FindByIdAsync(targetUserId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                var errors = string.Join("; ", removeResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to update user roles: {errors}");
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded)
        {
            var errors = string.Join("; ", addResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign role: {errors}");
        }

        user.Role = MapRoleNameToEnum(request.Role);
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return MapToProfileDto(user, request.Role);
    }

    public async Task<UserProfileDto> SetUserActiveStatusAsync(
        Guid targetUserId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(targetUserId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        user.IsActive = isActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles.FirstOrDefault() ?? MapRoleEnumToName(user.Role));
    }

    private static UserProfileDto MapToProfileDto(ApplicationUser user, string roleName)
    {
        return new UserProfileDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            ProfileImageUrl = user.ProfileImageUrl,
            Role = roleName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    private static string MapRoleEnumToName(UserRole role) => role switch
    {
        UserRole.SuperAdmin => RoleNames.SuperAdmin,
        UserRole.EventOrganiser => RoleNames.EventOrganiser,
        _ => RoleNames.Participant
    };

    private static UserRole MapRoleNameToEnum(string roleName) => roleName switch
    {
        RoleNames.SuperAdmin => UserRole.SuperAdmin,
        RoleNames.EventOrganiser => UserRole.EventOrganiser,
        _ => UserRole.Participant
    };
}
