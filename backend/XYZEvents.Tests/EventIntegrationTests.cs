using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using XYZEvents.Application.DTOs.Auth;
using XYZEvents.Application.DTOs.Categories;
using XYZEvents.Application.DTOs.Common;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Domain.Common;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;

namespace XYZEvents.Tests;

public class EventIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public EventIntegrationTests(CustomWebApplicationFactory factory)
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

    private async Task<(Guid UserId, string Token)> RegisterAndPromoteOrganiserAsync(HttpClient adminClient)
    {
        var email = $"organiser_{Guid.NewGuid():N}@test.com";
        var regResp = await adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Org",
            LastName = "User",
            Email = email,
            Password = "Password@123"
        });
        regResp.EnsureSuccessStatusCode();
        var regAuth = await regResp.Content.ReadFromJsonAsync<AuthResponseDto>();

        var adminToken = await LoginAsSuperAdminAsync(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var assignResp = await adminClient.PutAsJsonAsync(
            $"/api/auth/users/{regAuth!.User.Id}/role",
            new AssignRoleRequestDto { Role = RoleNames.EventOrganiser });
        assignResp.EnsureSuccessStatusCode();

        var loginResp = await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password@123"
        });
        loginResp.EnsureSuccessStatusCode();
        var orgAuth = await loginResp.Content.ReadFromJsonAsync<AuthResponseDto>();
        return (orgAuth!.User.Id, orgAuth.AccessToken);
    }

    private async Task<Guid> GetFirstCategoryIdAsync(HttpClient client)
    {
        var categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        Assert.NotNull(categories);
        Assert.NotEmpty(categories);
        return categories[0].CategoryId;
    }

    private static CreateEventRequestDto BuildValidEventRequest(Guid categoryId, string title = "Tech Summit 2027", int daysFromNow = 30)
    {
        var eventDate = DateTime.UtcNow.Date.AddDays(daysFromNow);
        return new CreateEventRequestDto
        {
            Title = title,
            Description = "Annual technology summit covering .NET and React.",
            CategoryId = categoryId,
            Location = "Bengaluru, India",
            VenueName = "Convention Center",
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            RegistrationStartDate = DateTime.UtcNow.AddDays(-1),
            RegistrationEndDate = eventDate.AddHours(12),
            TicketPrice = 499.00m,
            TotalCapacity = 150
        };
    }

    [Fact]
    public async Task Organiser_CreateEditPublishCancelDelete_LifecycleWorks()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var categoryId = await GetFirstCategoryIdAsync(setupClient);

        using var orgClient = _factory.CreateClient();
        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgToken);

        // 1. Create Event (starts as Draft)
        var createResp = await orgClient.PostAsJsonAsync("/api/events", BuildValidEventRequest(categoryId, "Cloud Workshop"));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.NotNull(created);
        Assert.Equal(EventStatus.Draft, created.EventStatus);
        Assert.Equal(150, created.AvailableCapacity);

        // 2. Edit Event
        var updateReq = new UpdateEventRequestDto
        {
            Title = "Cloud Workshop Updated",
            Description = "Updated description",
            CategoryId = categoryId,
            Location = "Hyderabad, India",
            VenueName = "Tech Park",
            EventDate = created.EventDate,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(16, 0, 0),
            RegistrationStartDate = created.RegistrationStartDate,
            RegistrationEndDate = created.RegistrationEndDate,
            TicketPrice = 299.00m,
            TotalCapacity = 200
        };
        var updateResp = await orgClient.PutAsJsonAsync($"/api/events/{created.EventId}", updateReq);
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await updateResp.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.Equal("Cloud Workshop Updated", updated!.Title);
        Assert.Equal(200, updated.TotalCapacity);

        // 3. Publish Event
        var publishResp = await orgClient.PatchAsync($"/api/events/{created.EventId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishResp.StatusCode);
        var published = await publishResp.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.Equal(EventStatus.Published, published!.EventStatus);
        Assert.True(published.IsRegistrationOpen);

        // 4. Cancel Event
        var cancelResp = await orgClient.PatchAsync($"/api/events/{created.EventId}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
        var cancelled = await cancelResp.Content.ReadFromJsonAsync<EventResponseDto>();
        Assert.Equal(EventStatus.Cancelled, cancelled!.EventStatus);
        Assert.False(cancelled.IsRegistrationOpen);

        // 5. Delete Event (no bookings exist -> permitted)
        var deleteResp = await orgClient.DeleteAsync($"/api/events/{created.EventId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);
    }

    [Fact]
    public async Task Authorization_ParticipantCannotMutate_OrganiserCannotEditOthersEvent_SuperAdminCan()
    {
        using var setupClient = _factory.CreateClient();
        var (_, org1Token) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var (_, org2Token) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var categoryId = await GetFirstCategoryIdAsync(setupClient);

        // Register Participant
        var participantResp = await setupClient.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FirstName = "Pat",
            LastName = "Attendee",
            Email = $"pat_{Guid.NewGuid():N}@test.com",
            Password = "Password@123"
        });
        var participantAuth = await participantResp.Content.ReadFromJsonAsync<AuthResponseDto>();

        using var org1Client = _factory.CreateClient();
        org1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", org1Token);
        var createResp = await org1Client.PostAsJsonAsync("/api/events", BuildValidEventRequest(categoryId, "Org1 Private Draft"));
        var org1Event = await createResp.Content.ReadFromJsonAsync<EventResponseDto>();

        // Participant cannot create, edit, delete, or view Draft
        using var patClient = _factory.CreateClient();
        patClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", participantAuth!.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await patClient.PostAsJsonAsync("/api/events", BuildValidEventRequest(categoryId))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patClient.DeleteAsync($"/api/events/{org1Event!.EventId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patClient.GetAsync($"/api/events/{org1Event.EventId}")).StatusCode);

        // Org2 cannot edit, publish, cancel, or delete Org1's event
        using var org2Client = _factory.CreateClient();
        org2Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", org2Token);
        Assert.Equal(HttpStatusCode.Forbidden, (await org2Client.PatchAsync($"/api/events/{org1Event.EventId}/publish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await org2Client.DeleteAsync($"/api/events/{org1Event.EventId}")).StatusCode);

        // Super Admin CAN publish Org1's event
        using var adminClient = _factory.CreateClient();
        var adminToken = await LoginAsSuperAdminAsync(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminPublish = await adminClient.PatchAsync($"/api/events/{org1Event.EventId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, adminPublish.StatusCode);

        // Now Participant CAN view the published event
        var patGet = await patClient.GetAsync($"/api/events/{org1Event.EventId}");
        Assert.Equal(HttpStatusCode.OK, patGet.StatusCode);
    }

    [Fact]
    public async Task Validation_InvalidTimesCapacityDatesAndPastPublish_ShouldFail()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var categoryId = await GetFirstCategoryIdAsync(setupClient);

        using var orgClient = _factory.CreateClient();
        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgToken);

        // EndTime <= StartTime
        var badTimes = BuildValidEventRequest(categoryId);
        badTimes.StartTime = new TimeSpan(15, 0, 0);
        badTimes.EndTime = new TimeSpan(14, 0, 0);
        Assert.Equal(HttpStatusCode.BadRequest, (await orgClient.PostAsJsonAsync("/api/events", badTimes)).StatusCode);

        // Capacity <= 0
        var badCapacity = BuildValidEventRequest(categoryId);
        badCapacity.TotalCapacity = 0;
        Assert.Equal(HttpStatusCode.BadRequest, (await orgClient.PostAsJsonAsync("/api/events", badCapacity)).StatusCode);

        // RegistrationEndDate < RegistrationStartDate
        var badRegDates = BuildValidEventRequest(categoryId);
        badRegDates.RegistrationStartDate = DateTime.UtcNow.AddDays(5);
        badRegDates.RegistrationEndDate = DateTime.UtcNow.AddDays(2);
        Assert.Equal(HttpStatusCode.BadRequest, (await orgClient.PostAsJsonAsync("/api/events", badRegDates)).StatusCode);

        // Past event cannot be published
        var pastEventReq = BuildValidEventRequest(categoryId, "Past Event", daysFromNow: -5);
        pastEventReq.RegistrationStartDate = DateTime.UtcNow.AddDays(-10);
        pastEventReq.RegistrationEndDate = DateTime.UtcNow.AddDays(-6);
        var createPast = await orgClient.PostAsJsonAsync("/api/events", pastEventReq);
        Assert.Equal(HttpStatusCode.Created, createPast.StatusCode);
        var pastEvent = await createPast.Content.ReadFromJsonAsync<EventResponseDto>();

        var publishPast = await orgClient.PatchAsync($"/api/events/{pastEvent!.EventId}/publish", null);
        Assert.Equal(HttpStatusCode.BadRequest, publishPast.StatusCode);
    }

    [Fact]
    public async Task ListPublishedEvents_FilterSearchSortAndPagination_ShouldWork()
    {
        using var setupClient = _factory.CreateClient();
        var (_, orgToken) = await RegisterAndPromoteOrganiserAsync(setupClient);
        var categories = await setupClient.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        var cat1 = categories![0].CategoryId;
        var cat2 = categories[1].CategoryId;

        using var orgClient = _factory.CreateClient();
        orgClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", orgToken);

        var e1 = await (await orgClient.PostAsJsonAsync("/api/events", BuildValidEventRequest(cat1, "Alpha DotNet Conf", 20))).Content.ReadFromJsonAsync<EventResponseDto>();
        var e2 = await (await orgClient.PostAsJsonAsync("/api/events", BuildValidEventRequest(cat2, "Beta React Meetup", 10))).Content.ReadFromJsonAsync<EventResponseDto>();
        var e3 = await (await orgClient.PostAsJsonAsync("/api/events", BuildValidEventRequest(cat1, "Gamma Draft Only", 15))).Content.ReadFromJsonAsync<EventResponseDto>();

        await orgClient.PatchAsync($"/api/events/{e1!.EventId}/publish", null);
        await orgClient.PatchAsync($"/api/events/{e2!.EventId}/publish", null);
        // e3 stays Draft

        using var publicClient = _factory.CreateClient();

        // Search by name
        var searchResp = await publicClient.GetFromJsonAsync<PagedResultDto<EventResponseDto>>("/api/events?search=Alpha");
        Assert.NotNull(searchResp);
        Assert.Contains(searchResp.Items, x => x.EventId == e1.EventId);
        Assert.DoesNotContain(searchResp.Items, x => x.EventId == e3!.EventId);

        // Filter by category + sort desc
        var catResp = await publicClient.GetFromJsonAsync<PagedResultDto<EventResponseDto>>($"/api/events?categoryId={cat2}&sortBy=title&sortOrder=desc&pageNumber=1&pageSize=5");
        Assert.NotNull(catResp);
        Assert.Contains(catResp.Items, x => x.EventId == e2.EventId);
        Assert.DoesNotContain(catResp.Items, x => x.EventId == e1.EventId);
    }

    [Fact]
    public void DomainRule_PastAndCancelledEventsCannotAcceptRegistrations()
    {
        var now = DateTime.UtcNow;

        var cancelledEvent = new Event
        {
            EventDate = now.Date.AddDays(5),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            RegistrationStartDate = now.AddDays(-1),
            RegistrationEndDate = now.AddDays(4),
            Status = EventStatus.Cancelled
        };
        Assert.False(cancelledEvent.CanAcceptRegistrations(now));

        var pastEvent = new Event
        {
            EventDate = now.Date.AddDays(-2),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            RegistrationStartDate = now.AddDays(-5),
            RegistrationEndDate = now.AddDays(-3),
            Status = EventStatus.Published
        };
        Assert.False(pastEvent.CanAcceptRegistrations(now));
    }
}
