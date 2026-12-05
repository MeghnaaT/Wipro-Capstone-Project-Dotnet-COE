using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using XYZEvents.Application.DTOs.Auth;
using XYZEvents.Application.DTOs.Bookings;
using XYZEvents.Application.DTOs.Categories;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Domain.Common;
using XYZEvents.Domain.Enums;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Tests;

public class BookingIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public BookingIntegrationTests(CustomWebApplicationFactory factory)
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

    private async Task<(Guid UserId, string Token)> RegisterParticipantAsync(HttpClient client)
    {
        var email = $"pat_{Guid.NewGuid():N}@test.com";
        var resp = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Pat",
            LastName = "User",
            Email = email,
            Password = "Password@123"
        });
        resp.EnsureSuccessStatusCode();
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponseDto>();
        return (auth!.User.Id, auth.AccessToken);
    }

    private async Task<(Guid UserId, string Token)> RegisterAndPromoteOrganiserAsync(HttpClient client)
    {
        var email = $"org_{Guid.NewGuid():N}@test.com";
        var reg = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Org",
            LastName = "User",
            Email = email,
            Password = "Password@123"
        });
        reg.EnsureSuccessStatusCode();
        var regAuth = await reg.Content.ReadFromJsonAsync<AuthResponseDto>();

        var adminToken = await LoginAsSuperAdminAsync(client);
        using var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var assign = await adminClient.PutAsJsonAsync(
            $"/api/auth/users/{regAuth!.User.Id}/role",
            new AssignRoleRequestDto { Role = RoleNames.EventOrganiser });
        assign.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password@123"
        });
        login.EnsureSuccessStatusCode();
        var orgAuth = await login.Content.ReadFromJsonAsync<AuthResponseDto>();
        return (orgAuth!.User.Id, orgAuth.AccessToken);
    }

    private async Task<EventResponseDto> CreateAndPublishEventAsync(
        string orgToken,
        int capacity = 2,
        DateTime? regStart = null,
        DateTime? regEnd = null)
    {
        using var orgClient = _factory.CreateClient();
        var categories = await orgClient.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        var categoryId = categories![0].CategoryId;

        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgToken);
        var eventDate = DateTime.UtcNow.Date.AddDays(15);

        var createResp = await orgClient.PostAsJsonAsync("/api/events", new CreateEventRequestDto
        {
            Title = $"Event_{Guid.NewGuid():N}",
            Description = "Booking test event",
            CategoryId = categoryId,
            Location = "Chennai",
            VenueName = "Main Hall",
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            RegistrationStartDate = regStart ?? DateTime.UtcNow.AddDays(-1),
            RegistrationEndDate = regEnd ?? eventDate.AddHours(10),
            TicketPrice = 100.00m,
            TotalCapacity = capacity
        });
        createResp.EnsureSuccessStatusCode();
        var created = await createResp.Content.ReadFromJsonAsync<EventResponseDto>();

        var pubResp = await orgClient.PatchAsync($"/api/events/{created!.EventId}/publish", null);
        pubResp.EnsureSuccessStatusCode();
        return (await pubResp.Content.ReadFromJsonAsync<EventResponseDto>())!;
    }

    [Fact]
    public async Task NormalBooking_And_DuplicateBooking_ShouldWorkAndEnforceUniqueness()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var publishedEvent = await CreateAndPublishEventAsync(orgToken, capacity: 5);
        var (patId, patToken) = await RegisterParticipantAsync(setupClient);

        using var patClient = _factory.CreateClient();
        patClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", patToken);

        // Normal booking
        var bookResp = await patClient.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            EventId = publishedEvent.EventId
        });
        Assert.Equal(HttpStatusCode.Created, bookResp.StatusCode);
        var booking = await bookResp.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.NotNull(booking);
        Assert.Equal(BookingStatus.Confirmed, booking.BookingStatus);
        Assert.StartsWith("XYZ-", booking.BookingReference);

        // Duplicate booking prevented
        var dupResp = await patClient.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            EventId = publishedEvent.EventId
        });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Verify DB state & available capacity
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var count = await db.Bookings.CountAsync(b => b.EventId == publishedEvent.EventId && b.ParticipantId == patId);
        Assert.Equal(1, count);

        var eventDetails = await patClient.GetFromJsonAsync<EventResponseDto>($"/api/events/{publishedEvent.EventId}");
        Assert.Equal(4, eventDetails!.AvailableCapacity);

        var myBookings = await patClient.GetFromJsonAsync<List<BookingResponseDto>>("/api/bookings/my");
        Assert.NotNull(myBookings);
        Assert.Single(myBookings);
    }

    [Fact]
    public async Task FullCapacity_WaitlistInsertion_Cancellation_And_FifoPromotion_ShouldWork()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var publishedEvent = await CreateAndPublishEventAsync(orgToken, capacity: 1);

        var (_, p1Token) = await RegisterParticipantAsync(setupClient);
        var (_, p2Token) = await RegisterParticipantAsync(setupClient);
        var (_, p3Token) = await RegisterParticipantAsync(setupClient);

        using var c1 = _factory.CreateClient();
        c1.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", p1Token);
        using var c2 = _factory.CreateClient();
        c2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", p2Token);
        using var c3 = _factory.CreateClient();
        c3.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", p3Token);

        var b1 = await (await c1.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto { EventId = publishedEvent.EventId })).Content.ReadFromJsonAsync<BookingResponseDto>();
        var b2 = await (await c2.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto { EventId = publishedEvent.EventId })).Content.ReadFromJsonAsync<BookingResponseDto>();
        var b3 = await (await c3.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto { EventId = publishedEvent.EventId })).Content.ReadFromJsonAsync<BookingResponseDto>();

        Assert.Equal(BookingStatus.Confirmed, b1!.BookingStatus);
        Assert.Equal(BookingStatus.Waitlisted, b2!.BookingStatus);
        Assert.Equal(BookingStatus.Waitlisted, b3!.BookingStatus);

        // Unauthorized cancellation by p2 on p1's booking
        var unauthCancel = await c2.PatchAsync($"/api/bookings/{b1.BookingId}/cancel", null);
        Assert.Equal(HttpStatusCode.Forbidden, unauthCancel.StatusCode);

        // p1 cancels -> b2 (FIFO) must be promoted to Confirmed, b3 stays Waitlisted
        var cancelResp = await c1.PatchAsync($"/api/bookings/{b1.BookingId}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
        var cancelled = await cancelResp.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.Equal(BookingStatus.Cancelled, cancelled!.BookingStatus);
        Assert.NotNull(cancelled.CancellationDate);

        // Verify DB state
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var dbB1 = await db.Bookings.AsNoTracking().FirstAsync(b => b.Id == b1.BookingId);
        var dbB2 = await db.Bookings.AsNoTracking().FirstAsync(b => b.Id == b2.BookingId);
        var dbB3 = await db.Bookings.AsNoTracking().FirstAsync(b => b.Id == b3.BookingId);

        Assert.Equal(BookingStatus.Cancelled, dbB1.Status);
        Assert.Equal(BookingStatus.Confirmed, dbB2.Status);
        Assert.Equal(BookingStatus.Waitlisted, dbB3.Status);

        // Organiser views participants & marks attendance on promoted b2
        using var orgClient = _factory.CreateClient();
        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgToken);
        var participants = await orgClient.GetFromJsonAsync<List<BookingResponseDto>>($"/api/bookings/event/{publishedEvent.EventId}/participants");
        Assert.NotNull(participants);
        Assert.Equal(3, participants.Count);

        var attendResp = await orgClient.PatchAsJsonAsync($"/api/bookings/{b2.BookingId}/attendance", new MarkAttendanceRequestDto { Attended = true });
        Assert.Equal(HttpStatusCode.OK, attendResp.StatusCode);
        var attended = await attendResp.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.Equal(BookingStatus.Attended, attended!.BookingStatus);
    }

    [Fact]
    public async Task SimultaneousBookings_ShouldNeverExceedCapacity()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        const int capacity = 2;
        const int totalConcurrentUsers = 5;
        var publishedEvent = await CreateAndPublishEventAsync(orgToken, capacity: capacity);

        var clients = new List<HttpClient>();
        for (var i = 0; i < totalConcurrentUsers; i++)
        {
            var (_, token) = await RegisterParticipantAsync(setupClient);
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            clients.Add(client);
        }

        try
        {
            var tasks = clients.Select(c =>
                c.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto { EventId = publishedEvent.EventId }));
            var responses = await Task.WhenAll(tasks);

            Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var confirmedCount = await db.Bookings.CountAsync(b => b.EventId == publishedEvent.EventId && b.Status == BookingStatus.Confirmed);
            var waitlistedCount = await db.Bookings.CountAsync(b => b.EventId == publishedEvent.EventId && b.Status == BookingStatus.Waitlisted);

            Assert.Equal(capacity, confirmedCount);
            Assert.Equal(totalConcurrentUsers - capacity, waitlistedCount);
        }
        finally
        {
            foreach (var c in clients) c.Dispose();
        }
    }

    [Fact]
    public async Task InvalidRegistrationDates_And_CancelledEvent_ShouldRejectBookings()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var (_, patToken) = await RegisterParticipantAsync(setupClient);

        using var patClient = _factory.CreateClient();
        patClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", patToken);

        // 1. Registration window not open yet (starts in 2 days)
        var futureRegEvent = await CreateAndPublishEventAsync(
            orgToken,
            capacity: 10,
            regStart: DateTime.UtcNow.AddDays(2),
            regEnd: DateTime.UtcNow.AddDays(10));

        var closedRegResp = await patClient.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            EventId = futureRegEvent.EventId
        });
        Assert.Equal(HttpStatusCode.BadRequest, closedRegResp.StatusCode);

        // 2. Cancelled event cannot accept bookings
        var toCancelEvent = await CreateAndPublishEventAsync(orgToken, capacity: 10);
        using var orgClient = _factory.CreateClient();
        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgToken);
        await orgClient.PatchAsync($"/api/events/{toCancelEvent.EventId}/cancel", null);

        var cancelledEventResp = await patClient.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            EventId = toCancelEvent.EventId
        });
        Assert.Equal(HttpStatusCode.Conflict, cancelledEventResp.StatusCode);
    }
}
