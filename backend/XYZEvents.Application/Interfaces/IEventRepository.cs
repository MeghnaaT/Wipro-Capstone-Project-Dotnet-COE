using XYZEvents.Application.DTOs.Common;
using XYZEvents.Application.DTOs.Events;
using XYZEvents.Domain.Entities;

namespace XYZEvents.Application.Interfaces;

public interface IEventRepository
{
    Task<Event?> GetByIdWithDetailsAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<PagedResultDto<(Event Event, int BookedSeats)>> GetPagedAsync(
        EventFilterRequestDto filter,
        Guid? organizerIdFilter,
        bool publishedOnly,
        CancellationToken cancellationToken = default);
    Task<int> GetBookedSeatsAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<bool> HasAnyBookingsAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task AddAsync(Event eventEntity, CancellationToken cancellationToken = default);
    void Remove(Event eventEntity);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
