using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using XYZEvents.Application.DTOs.Auth;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Common;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"XYZEvents_TestDb_{Guid.NewGuid()}";

    public const string TestJwtSecret = "TestOnly_XYZEvents_JwtSecret_Min32Characters_2026!";
    public const string TestAdminEmail = "superadmin@xyzevents.test";
    public const string TestAdminPassword = "SuperAdmin@2026!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=XYZEventsTestDb;Trusted_Connection=True;");
        builder.UseSetting("JwtSettings:Issuer", "XYZEvents.API");
        builder.UseSetting("JwtSettings:Audience", "XYZEvents.Client");
        builder.UseSetting("JwtSettings:SecretKey", TestJwtSecret);
        builder.UseSetting("JwtSettings:ExpiryMinutes", "60");
        builder.UseSetting("SuperAdmin:Email", TestAdminEmail);
        builder.UseSetting("SuperAdmin:Password", TestAdminPassword);
        builder.UseSetting("SuperAdmin:FirstName", "Super");
        builder.UseSetting("SuperAdmin:LastName", "Admin");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));
            services.RemoveAll(typeof(ApplicationDbContext));

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}

public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_ShouldCreateParticipantAndReturnValidJwt()
    {
        using var client = _factory.CreateClient();
        var email = $"participant_{Guid.NewGuid():N}@test.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Alice",
            LastName = "Tester",
            Email = email,
            Password = "Password@123",
            PhoneNumber = "9876543210"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.Equal(RoleNames.Participant, auth.User.Role);
        Assert.Equal(email, auth.User.Email);

        // Verify JWT claims
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(auth.AccessToken);
        Assert.Equal(auth.User.Id.ToString(), jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal(email, jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(RoleNames.Participant, jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.True(jwt.ValidTo > DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ShouldReturnConflict()
    {
        using var client = _factory.CreateClient();
        var email = $"dup_{Guid.NewGuid():N}@test.com";
        var payload = new RegisterRequestDto
        {
            FirstName = "Bob",
            LastName = "Tester",
            Email = email,
            Password = "Password@123"
        };

        var first = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_ShouldReturnJwt()
    {
        using var client = _factory.CreateClient();
        var email = $"login_{Guid.NewGuid():N}@test.com";

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Carol",
            LastName = "Tester",
            Email = email,
            Password = "Password@123"
        });

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password@123"
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.Equal(RoleNames.Participant, auth.User.Role);
    }

    [Fact]
    public async Task Login_InvalidCredentials_ShouldReturnUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "nonexistent@test.com",
            Password = "WrongPassword@123"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_WithoutToken_ShouldReturnUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/auth/profile");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_WithValidJwt_ShouldGetAndUpdateProfile()
    {
        using var client = _factory.CreateClient();
        var email = $"profile_{Guid.NewGuid():N}@test.com";

        var regResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "David",
            LastName = "Original",
            Email = email,
            Password = "Password@123"
        });
        var auth = await regResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var getResponse = await client.GetAsync("/api/auth/profile");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updateResponse = await client.PutAsJsonAsync("/api/auth/profile", new UpdateProfileRequestDto
        {
            FirstName = "David",
            LastName = "Updated",
            PhoneNumber = "9998887776"
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(updated);
        Assert.Equal("Updated", updated.LastName);
        Assert.Equal("9998887776", updated.PhoneNumber);

        var logoutResponse = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
    }

    [Fact]
    public async Task RoleRestrictions_ParticipantCannotManageRoles_SuperAdminCan()
    {
        using var participantClient = _factory.CreateClient();
        var email = $"rolecheck_{Guid.NewGuid():N}@test.com";

        var regResponse = await participantClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Eve",
            LastName = "Participant",
            Email = email,
            Password = "Password@123"
        });
        var participantAuth = await regResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(participantAuth);

        participantClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", participantAuth.AccessToken);

        // Participant cannot access Super Admin endpoints
        var forbiddenUsers = await participantClient.GetAsync("/api/auth/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenUsers.StatusCode);

        var forbiddenAssign = await participantClient.PutAsJsonAsync(
            $"/api/auth/users/{participantAuth.User.Id}/role",
            new AssignRoleRequestDto { Role = RoleNames.EventOrganiser });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenAssign.StatusCode);

        // Super Admin can login and promote Participant -> Event Organiser
        using var adminClient = _factory.CreateClient();
        var adminLogin = await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = CustomWebApplicationFactory.TestAdminEmail,
            Password = CustomWebApplicationFactory.TestAdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(adminAuth);
        Assert.Equal(RoleNames.SuperAdmin, adminAuth.User.Role);

        adminClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);

        var usersResponse = await adminClient.GetAsync("/api/auth/users");
        Assert.Equal(HttpStatusCode.OK, usersResponse.StatusCode);

        var assignResponse = await adminClient.PutAsJsonAsync(
            $"/api/auth/users/{participantAuth.User.Id}/role",
            new AssignRoleRequestDto { Role = RoleNames.EventOrganiser });
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

        var updatedUser = await assignResponse.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(updatedUser);
        Assert.Equal(RoleNames.EventOrganiser, updatedUser.Role);
    }

    [Fact]
    public async Task PasswordReset_GenerateTokenAndResetPassword_ShouldAllowLoginWithNewPassword()
    {
        using var client = _factory.CreateClient();
        var email = $"reset_{Guid.NewGuid():N}@test.com";

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Frank",
            LastName = "Reset",
            Email = email,
            Password = "OldPassword@123"
        });

        // Forgot password endpoint never leaks token
        var forgotResp = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequestDto
        {
            Email = email
        });
        Assert.Equal(HttpStatusCode.OK, forgotResp.StatusCode);

        // Generate token via service to simulate email link token delivery
        using var scope = _factory.Services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var token = await authService.GeneratePasswordResetTokenAsync(new ForgotPasswordRequestDto { Email = email });
        Assert.False(string.IsNullOrWhiteSpace(token));

        var resetResp = await client.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequestDto
        {
            Email = email,
            Token = token!,
            NewPassword = "NewPassword@456"
        });
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);

        var loginWithNew = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "NewPassword@456"
        });
        Assert.Equal(HttpStatusCode.OK, loginWithNew.StatusCode);
    }

    [Fact]
    public async Task UserManagement_DeactivateAndReactivateUser_ShouldControlLogin()
    {
        using var client = _factory.CreateClient();
        var email = $"usermgmt_{Guid.NewGuid():N}@test.com";

        var reg = await (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Grace",
            LastName = "User",
            Email = email,
            Password = "Password@123"
        })).Content.ReadFromJsonAsync<AuthResponseDto>();

        // Participant cannot deactivate users
        using var patClient = _factory.CreateClient();
        patClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reg!.AccessToken);
        var forbiddenResp = await patClient.PatchAsync($"/api/auth/users/{reg.User.Id}/status?isActive=false", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // Super Admin deactivates user -> login fails
        using var adminClient = _factory.CreateClient();
        var adminLogin = await (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = CustomWebApplicationFactory.TestAdminEmail,
            Password = CustomWebApplicationFactory.TestAdminPassword
        })).Content.ReadFromJsonAsync<AuthResponseDto>();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminLogin!.AccessToken);

        var deactivateResp = await adminClient.PatchAsync($"/api/auth/users/{reg.User.Id}/status?isActive=false", null);
        Assert.Equal(HttpStatusCode.OK, deactivateResp.StatusCode);

        var blockedLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password@123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, blockedLogin.StatusCode);

        // Super Admin reactivates user -> login succeeds
        var reactivateResp = await adminClient.PatchAsync($"/api/auth/users/{reg.User.Id}/status?isActive=true", null);
        Assert.Equal(HttpStatusCode.OK, reactivateResp.StatusCode);

        var okLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password@123"
        });
        Assert.Equal(HttpStatusCode.OK, okLogin.StatusCode);
    }

    [Fact]
    public async Task Security_PublicRegistration_CannotEscalateRole()
    {
        using var client = _factory.CreateClient();
        var email = $"escalate_{Guid.NewGuid():N}@test.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Sneaky",
            lastName = "User",
            email,
            password = "Password@123",
            role = RoleNames.SuperAdmin
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.Equal(RoleNames.Participant, auth!.User.Role);
    }
}
