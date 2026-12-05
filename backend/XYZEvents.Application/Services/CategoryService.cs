using XYZEvents.Application.DTOs.Categories;
using XYZEvents.Application.Interfaces;
using XYZEvents.Domain.Entities;

namespace XYZEvents.Application.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllActiveAsync(cancellationToken);
        return categories.Select(c => new CategoryDto
        {
            CategoryId = c.Id,
            Name = c.Name,
            Description = c.Description,
            IconName = c.IconName,
            IsActive = c.IsActive
        }).ToList();
    }

    public async Task<CategoryDto> CreateCategoryAsync(
        CreateCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Category name is required.");
        }

        if (await _categoryRepository.ExistsByNameAsync(name, cancellationToken))
        {
            throw new InvalidOperationException($"Category '{name}' already exists.");
        }

        var category = new EventCategory
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = request.Description?.Trim(),
            IconName = request.IconName?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return new CategoryDto
        {
            CategoryId = category.Id,
            Name = category.Name,
            Description = category.Description,
            IconName = category.IconName,
            IsActive = category.IsActive
        };
    }
}
