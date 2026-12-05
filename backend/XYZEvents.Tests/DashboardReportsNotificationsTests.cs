using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using XYZEvents.Application.DTOs.Auth;
using XYZEvents.Application.DTOs.Bookings;
using XYZEvents.Application.DTOs.Categories;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Domain.Common;

namespace XYZEvents.Tests;

public class DashboardReportsNotificationsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public DashboardReportsNotificationsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> LoginAsSuperAdminAsync(HttpClient client)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = CustomWebApplicationFactory.TestAdminEmail,
            Password = CustomWebApplicationFactory.TestAdminPassword
        });
        resp.EnsureSuccessStatusCode();
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponseDto>();
        return auth!.AccessToken;
    }

    [Fact]
    public async Task Dashboards_Reports_CsvExport_And_Notifications_ShouldWorkEndToEnd()
    {
        using var setupClient = _factory.CreateClient();
        var adminToken = await LoginAsSuperAdminAsync(setupClient);

        // Register Organiser & Participant
        var orgEmail = $"rep_org_{Guid.NewGuid():N}@test.com";
        var orgReg = await (await setupClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Rep",
            LastName = "Org",
            Email = orgEmail,
            Password = "Password@123"
        })).Content.ReadFromJsonAsync<AuthResponseDto>();

        using var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await adminClient.PutAsJsonAsync($"/api/auth/users/{orgReg!.User.Id}/role", new AssignRoleRequestDto { Role = RoleNames.EventOrganiser });

        var orgLogin = await (await setupClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = orgEmail,
            Password = "Password@123"
        })).Content.ReadFromJsonAsync<AuthResponseDto>();

        var patLogin = await (await setupClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Rep",
            LastName = "Pat",
            Email = $"rep_pat_{Guid.NewGuid():N}@test.com",
            Password = "Password@123"
        })).Content.ReadFromJsonAsync<AuthResponseDto>();

        // Organiser creates & publishes event
        var categories = await setupClient.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        using var orgClient = _factory.CreateClient();
        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgLogin!.AccessToken);
        var eventDate = DateTime.UtcNow.Date.AddDays(20);
        var createdEvent = await (await orgClient.PostAsJsonAsync("/api/events", new CreateEventRequestDto
        {
            Title = "Report Test Summit",
            Description = "Testing dashboards and reports",
            CategoryId = categories![0].CategoryId,
            Location = "Pune",
            VenueName = "Auditorium",
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            RegistrationStartDate = DateTime.UtcNow.AddDays(-1),
            RegistrationEndDate = eventDate.AddHours(10),
            TicketPrice = 250,
            TotalCapacity = 10
        })).Content.ReadFromJsonAsync<EventResponseDto>();
        await orgClient.PatchAsync($"/api/events/{createdEvent!.EventId}/publish", null);

        // Participant books event
        using var patClient = _factory.CreateClient();
        patClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", patLogin!.AccessToken);
        await patClient.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto { EventId = createdEvent.EventId });

        // Organiser sends event reminders
        var reminderResp = await orgClient.PostAsync($"/api/notifications/send-reminders/{createdEvent.EventId}", null);
        Assert.Equal(HttpStatusCode.OK, reminderResp.StatusCode);

        // Organiser cancels event -> sends EventUpdate notification
        await orgClient.PatchAsync($"/api/events/{createdEvent.EventId}/cancel", null);

        // Participant checks notifications (BookingConfirmation, EventReminder, EventUpdate)
        var notifs = await patClient.GetFromJsonAsync<List<JsonElement>>("/api/notifications/my");
        Assert.NotNull(notifs);
        Assert.True(notifs.Count >= 3);

        var readAllResp = await patClient.PatchAsync("/api/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.OK, readAllResp.StatusCode);

        // Check all 3 dashboards
        var adminDash = await adminClient.GetAsync("/api/reports/admin-dashboard");
        Assert.Equal(HttpStatusCode.OK, adminDash.StatusCode);

        var orgDash = await orgClient.GetAsync("/api/reports/organiser-dashboard");
        Assert.Equal(HttpStatusCode.OK, orgDash.StatusCode);

        var patDash = await patClient.GetAsync("/api/reports/participant-dashboard");
        Assert.Equal(HttpStatusCode.OK, patDash.StatusCode);

        // Check detailed report + CSV export
        var detailedResp = await orgClient.GetAsync($"/api/reports/detailed?reportType=bookings&eventId={createdEvent.EventId}");
        Assert.Equal(HttpStatusCode.OK, detailedResp.StatusCode);

        var csvResp = await orgClient.GetAsync($"/api/reports/export-csv?reportType=participants&eventId={createdEvent.EventId}");
        Assert.Equal(HttpStatusCode.OK, csvResp.StatusCode);
        Assert.Equal("text/csv", csvResp.Content.Headers.ContentType?.MediaType);
        var csvText = await csvResp.Content.ReadAsStringAsync();
        Assert.Contains("Report Test Summit", csvText);
    }
}
