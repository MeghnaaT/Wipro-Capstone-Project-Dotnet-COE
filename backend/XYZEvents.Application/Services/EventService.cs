using XYZEvents.Application.DTOs.Common;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;
using XYZEvents.Domain.Exceptions;

namespace XYZEvents.Application.Services;

public sealed class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly INotificationService _notificationService;

    public EventService(
        IEventRepository eventRepository,
        ICategoryRepository categoryRepository,
        INotificationService notificationService)
    {
        _eventRepository = eventRepository;
        _categoryRepository = categoryRepository;
        _notificationService = notificationService;
    }

    public async Task<EventResponseDto> CreateEventAsync(
        CreateEventRequestDto request,
        Guid organizerId,
        CancellationToken cancellationToken = default)
    {
        ValidateEventDetails(
            request.Title,
            request.TotalCapacity,
            request.EventDate,
            request.StartTime,
            request.EndTime,
            request.RegistrationStartDate,
            request.RegistrationEndDate);

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Event category not found.");

        if (!category.IsActive)
        {
            throw new ArgumentException("Selected event category is not active.");
        }

        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = request.CategoryId,
            Location = request.Location.Trim(),
            VenueName = request.VenueName.Trim(),
            BannerImageUrl = request.BannerImageUrl?.Trim(),
            EventDate = request.EventDate.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            RegistrationStartDate = request.RegistrationStartDate,
            RegistrationEndDate = request.RegistrationEndDate,
            TicketPrice = request.TicketPrice,
            TotalCapacity = request.TotalCapacity,
            OrganizerId = organizerId,
            Status = EventStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        await _eventRepository.AddAsync(eventEntity, cancellationToken);
        await _eventRepository.SaveChangesAsync(cancellationToken);

        var created = await _eventRepository.GetByIdWithDetailsAsync(eventEntity.Id, cancellationToken)
            ?? eventEntity;

        return MapToResponseDto(created, 0);
    }

    public async Task<EventResponseDto> UpdateEventAsync(
        Guid eventId,
        UpdateEventRequestDto request,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await _eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new KeyNotFoundException("Event not found.");

        EnsureCanManageEvent(eventEntity, currentUserId, isSuperAdmin);

        if (eventEntity.Status is EventStatus.Cancelled or EventStatus.Completed)
        {
            throw new InvalidOperationException("Cancelled or completed events cannot be edited.");
        }

        ValidateEventDetails(
            request.Title,
            request.TotalCapacity,
            request.EventDate,
            request.StartTime,
            request.EndTime,
            request.RegistrationStartDate,
            request.RegistrationEndDate);

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Event category not found.");

        if (!category.IsActive)
        {
            throw new ArgumentException("Selected event category is not active.");
        }

        var bookedSeats = await _eventRepository.GetBookedSeatsAsync(eventId, cancellationToken);
        if (request.TotalCapacity < bookedSeats)
        {
            throw new ArgumentException($"Total capacity cannot be less than already booked seats ({bookedSeats}).");
        }

        eventEntity.Title = request.Title.Trim();
        eventEntity.Description = request.Description.Trim();
        eventEntity.CategoryId = request.CategoryId;
        eventEntity.Location = request.Location.Trim();
        eventEntity.VenueName = request.VenueName.Trim();
        eventEntity.BannerImageUrl = request.BannerImageUrl?.Trim();
        eventEntity.EventDate = request.EventDate.Date;
        eventEntity.StartTime = request.StartTime;
        eventEntity.EndTime = request.EndTime;
        eventEntity.RegistrationStartDate = request.RegistrationStartDate;
        eventEntity.RegistrationEndDate = request.RegistrationEndDate;
        eventEntity.TicketPrice = request.TicketPrice;
        eventEntity.TotalCapacity = request.TotalCapacity;
        eventEntity.UpdatedAt = DateTime.UtcNow;

        await _eventRepository.SaveChangesAsync(cancellationToken);

        var updated = await _eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? eventEntity;

        return MapToResponseDto(updated, bookedSeats);
    }

    public async Task DeleteEventAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await _eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new KeyNotFoundException("Event not found.");

        EnsureCanManageEvent(eventEntity, currentUserId, isSuperAdmin);

        if (await _eventRepository.HasAnyBookingsAsync(eventId, cancellationToken))
        {
            throw new InvalidOperationException("Events with existing bookings cannot be deleted. Cancel the event instead.");
        }

        _eventRepository.Remove(eventEntity);
        await _eventRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<EventResponseDto> PublishEventAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await _eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new KeyNotFoundException("Event not found.");

        EnsureCanManageEvent(eventEntity, currentUserId, isSuperAdmin);

        if (eventEntity.Status != EventStatus.Draft)
        {
            throw new InvalidOperationException("Only draft events can be published.");
        }

        ValidateEventDetails(
            eventEntity.Title,
            eventEntity.TotalCapacity,
            eventEntity.EventDate,
            eventEntity.StartTime,
            eventEntity.EndTime,
            eventEntity.RegistrationStartDate,
            eventEntity.RegistrationEndDate);

        if (eventEntity.GetEventEndDateTimeUtc() <= DateTime.UtcNow)
        {
            throw new ArgumentException("Past events cannot be published.");
        }

        eventEntity.Status = EventStatus.Published;
        eventEntity.UpdatedAt = DateTime.UtcNow;

        await _eventRepository.SaveChangesAsync(cancellationToken);

        var bookedSeats = await _eventRepository.GetBookedSeatsAsync(eventId, cancellationToken);
        return MapToResponseDto(eventEntity, bookedSeats);
    }

    public async Task<EventResponseDto> CancelEventAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await _eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new KeyNotFoundException("Event not found.");

        EnsureCanManageEvent(eventEntity, currentUserId, isSuperAdmin);

        if (eventEntity.Status == EventStatus.Cancelled)
        {
            throw new InvalidOperationException("Event is already cancelled.");
        }

        if (eventEntity.Status == EventStatus.Completed)
        {
            throw new InvalidOperationException("Completed events cannot be cancelled.");
        }

        eventEntity.Status = EventStatus.Cancelled;
        eventEntity.UpdatedAt = DateTime.UtcNow;

        await _eventRepository.SaveChangesAsync(cancellationToken);
        await _notificationService.NotifyEventCancelledAsync(eventEntity.Id, eventEntity.Title, cancellationToken);

        var bookedSeats = await _eventRepository.GetBookedSeatsAsync(eventId, cancellationToken);
        return MapToResponseDto(eventEntity, bookedSeats);
    }

    public async Task<EventResponseDto> GetEventByIdAsync(
        Guid eventId,
        Guid? currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await _eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new KeyNotFoundException("Event not found.");

        if (eventEntity.Status == EventStatus.Draft &&
            !isSuperAdmin &&
            (!currentUserId.HasValue || eventEntity.OrganizerId != currentUserId.Value))
        {
            throw new ForbiddenException("You do not have permission to view this draft event.");
        }

        var bookedSeats = await _eventRepository.GetBookedSeatsAsync(eventId, cancellationToken);
        return MapToResponseDto(eventEntity, bookedSeats);
    }

    public async Task<PagedResultDto<EventResponseDto>> GetPublishedEventsAsync(
        EventFilterRequestDto filter,
        CancellationToken cancellationToken = default)
    {
        var normalizedFilter = NormalizeFilter(filter);
        var paged = await _eventRepository.GetPagedAsync(
            normalizedFilter,
            organizerIdFilter: null,
            publishedOnly: true,
            cancellationToken);

        return new PagedResultDto<EventResponseDto>
        {
            Items = paged.Items.Select(x => MapToResponseDto(x.Event, x.BookedSeats)).ToList(),
            TotalCount = paged.TotalCount,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize
        };
    }

    public async Task<PagedResultDto<EventResponseDto>> GetManagedEventsAsync(
        EventFilterRequestDto filter,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default)
    {
        var normalizedFilter = NormalizeFilter(filter);
        Guid? organizerFilter = isSuperAdmin ? null : currentUserId;

        var paged = await _eventRepository.GetPagedAsync(
            normalizedFilter,
            organizerIdFilter: organizerFilter,
            publishedOnly: false,
            cancellationToken);

        return new PagedResultDto<EventResponseDto>
        {
            Items = paged.Items.Select(x => MapToResponseDto(x.Event, x.BookedSeats)).ToList(),
            TotalCount = paged.TotalCount,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize
        };
    }

    private static void EnsureCanManageEvent(Event eventEntity, Guid currentUserId, bool isSuperAdmin)
    {
        if (!isSuperAdmin && eventEntity.OrganizerId != currentUserId)
        {
            throw new ForbiddenException("You can only manage events that you created.");
        }
    }

    private static void ValidateEventDetails(
        string title,
        int totalCapacity,
        DateTime eventDate,
        TimeSpan startTime,
        TimeSpan endTime,
        DateTime registrationStartDate,
        DateTime registrationEndDate)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Event title is mandatory.");
        }

        if (totalCapacity <= 0)
        {
            throw new ArgumentException("Total capacity must be positive.");
        }

        if (endTime <= startTime)
        {
            throw new ArgumentException("End time must be after start time.");
        }

        if (registrationEndDate < registrationStartDate)
        {
            throw new ArgumentException("Registration end date must be on or after registration start date.");
        }

        var eventEndDateTime = eventDate.Date.Add(endTime);
        if (registrationEndDate > eventEndDateTime)
        {
            throw new ArgumentException("Registration end date cannot be after the event ends.");
        }
    }

    private static EventFilterRequestDto NormalizeFilter(EventFilterRequestDto filter)
    {
        filter.PageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        filter.PageSize = filter.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => filter.PageSize
        };
        return filter;
    }

    private static EventResponseDto MapToResponseDto(Event entity, int bookedSeats)
    {
        var availableCapacity = Math.Max(0, entity.TotalCapacity - bookedSeats);
        var organizerName = entity.Organizer is null
            ? string.Empty
            : $"{entity.Organizer.FirstName} {entity.Organizer.LastName}".Trim();

        return new EventResponseDto
        {
            EventId = entity.Id,
            Title = entity.Title,
            Description = entity.Description,
            CategoryId = entity.CategoryId,
            CategoryName = entity.Category?.Name ?? string.Empty,
            Location = entity.Location,
            VenueName = entity.VenueName,
            BannerImageUrl = entity.BannerImageUrl,
            EventDate = entity.EventDate,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            RegistrationStartDate = entity.RegistrationStartDate,
            RegistrationEndDate = entity.RegistrationEndDate,
            TicketPrice = entity.TicketPrice,
            TotalCapacity = entity.TotalCapacity,
            BookedSeats = bookedSeats,
            AvailableCapacity = availableCapacity,
            OrganizerId = entity.OrganizerId,
            OrganizerName = organizerName,
            EventStatus = entity.Status,
            EventStatusName = entity.Status.ToString(),
            IsRegistrationOpen = entity.CanAcceptRegistrations(DateTime.UtcNow) && availableCapacity > 0,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
