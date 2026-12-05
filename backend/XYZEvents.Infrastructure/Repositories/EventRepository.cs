using Microsoft.EntityFrameworkCore;
using XYZEvents.Application.DTOs.Common;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Infrastructure.Repositories;

public sealed class EventRepository : IEventRepository
{
    private readonly ApplicationDbContext _context;

    public EventRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Event?> GetByIdWithDetailsAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Events
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);
    }

    public async Task<PagedResultDto<(Event Event, int BookedSeats)>> GetPagedAsync(
        EventFilterRequestDto filter,
        Guid? organizerIdFilter,
        bool publishedOnly,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .AsQueryable();

        if (publishedOnly)
        {
            query = query.Where(e => e.Status == EventStatus.Published);
        }
        else if (filter.Status.HasValue)
        {
            query = query.Where(e => e.Status == filter.Status.Value);
        }

        if (organizerIdFilter.HasValue)
        {
            query = query.Where(e => e.OrganizerId == organizerIdFilter.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(e => e.Title.ToLower().Contains(term));
        }

        if (filter.EventDate.HasValue)
        {
            var targetDate = filter.EventDate.Value.Date;
            query = query.Where(e => e.EventDate == targetDate);
        }

        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.Date;
            query = query.Where(e => e.EventDate >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var to = filter.ToDate.Value.Date;
            query = query.Where(e => e.EventDate <= to);
        }

        var isDesc = string.Equals(filter.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy.Trim().ToLowerInvariant() switch
        {
            "title" => isDesc ? query.OrderByDescending(e => e.Title) : query.OrderBy(e => e.Title),
            "createdat" => isDesc ? query.OrderByDescending(e => e.CreatedAt) : query.OrderBy(e => e.CreatedAt),
            "totalcapacity" => isDesc ? query.OrderByDescending(e => e.TotalCapacity) : query.OrderBy(e => e.TotalCapacity),
            _ => isDesc
                ? query.OrderByDescending(e => e.EventDate).ThenByDescending(e => e.StartTime)
                : query.OrderBy(e => e.EventDate).ThenBy(e => e.StartTime)
        };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(e => new
            {
                Event = e,
                BookedSeats = e.Bookings
                    .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended)
                    .Sum(b => (int?)b.TicketQuantity) ?? 0
            })
            .ToListAsync(cancellationToken);

        return new PagedResultDto<(Event Event, int BookedSeats)>
        {
            Items = items.Select(x => (x.Event, x.BookedSeats)).ToList(),
            TotalCount = totalCount,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize
        };
    }

    public async Task<int> GetBookedSeatsAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .Where(b => b.EventId == eventId &&
                        (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended))
            .SumAsync(b => (int?)b.TicketQuantity, cancellationToken) ?? 0;
    }

    public async Task<bool> HasAnyBookingsAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .AnyAsync(b => b.EventId == eventId, cancellationToken);
    }

    public async Task AddAsync(Event eventEntity, CancellationToken cancellationToken = default)
    {
        await _context.Events.AddAsync(eventEntity, cancellationToken);
    }

    public void Remove(Event eventEntity)
    {
        _context.Events.Remove(eventEntity);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
