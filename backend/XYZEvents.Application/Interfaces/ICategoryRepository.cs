using XYZEvents.Domain.Entities;

namespace XYZEvents.Application.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<EventCategory>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<EventCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);
    Task AddAsync(EventCategory category, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
