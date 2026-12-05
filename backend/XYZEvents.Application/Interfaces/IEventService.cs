using XYZEvents.Application.DTOs.Common;
using XYZEvents.Application.DTOs.Events;

namespace XYZEvents.Application.Interfaces;

public interface IEventService
{
    Task<EventResponseDto> CreateEventAsync(
        CreateEventRequestDto request,
        Guid organizerId,
        CancellationToken cancellationToken = default);

    Task<EventResponseDto> UpdateEventAsync(
        Guid eventId,
        UpdateEventRequestDto request,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task DeleteEventAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<EventResponseDto> PublishEventAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<EventResponseDto> CancelEventAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<EventResponseDto> GetEventByIdAsync(
        Guid eventId,
        Guid? currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<EventResponseDto>> GetPublishedEventsAsync(
        EventFilterRequestDto filter,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<EventResponseDto>> GetManagedEventsAsync(
        EventFilterRequestDto filter,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);
}
