using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XYZEvents.Application.DTOs.Common;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Common;

namespace XYZEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private const string EventManagersRoles = $"{RoleNames.SuperAdmin},{RoleNames.EventOrganiser}";
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResultDto<EventResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<EventResponseDto>>> GetPublishedEvents(
        [FromQuery] EventFilterRequestDto filter,
        CancellationToken cancellationToken)
    {
        var result = await _eventService.GetPublishedEventsAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("manage")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(PagedResultDto<EventResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultDto<EventResponseDto>>> GetManagedEvents(
        [FromQuery] EventFilterRequestDto filter,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var result = await _eventService.GetManagedEventsAsync(filter, userId, isSuperAdmin, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponseDto>> GetEventById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetOptionalUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var result = await _eventService.GetEventByIdAsync(id, userId, isSuperAdmin, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EventResponseDto>> CreateEvent(
        [FromBody] CreateEventRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var created = await _eventService.CreateEventAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetEventById), new { id = created.EventId }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponseDto>> UpdateEvent(
        Guid id,
        [FromBody] UpdateEventRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var updated = await _eventService.UpdateEventAsync(id, request, userId, isSuperAdmin, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        await _eventService.DeleteEventAsync(id, userId, isSuperAdmin, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/publish")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventResponseDto>> PublishEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var published = await _eventService.PublishEventAsync(id, userId, isSuperAdmin, cancellationToken);
        return Ok(published);
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Roles = EventManagersRoles)]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventResponseDto>> CancelEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var isSuperAdmin = User.IsInRole(RoleNames.SuperAdmin);
        var cancelled = await _eventService.CancelEventAsync(id, userId, isSuperAdmin, cancellationToken);
        return Ok(cancelled);
    }

    private Guid GetRequiredUserId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user identity claim.");
        }
        return userId;
    }

    private Guid? GetOptionalUserId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(rawId, out var userId) ? userId : null;
    }
}
