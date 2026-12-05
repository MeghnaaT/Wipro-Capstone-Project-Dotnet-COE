using Microsoft.EntityFrameworkCore;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Entities;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Infrastructure.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly ApplicationDbContext _context;

    public CategoryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<EventCategory>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _context.EventCategories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<EventCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.EventCategories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLowerInvariant();
        return await _context.EventCategories
            .AnyAsync(c => c.Name.ToLower() == normalized, cancellationToken);
    }

    public async Task AddAsync(EventCategory category, CancellationToken cancellationToken = default)
    {
        await _context.EventCategories.AddAsync(category, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
