using Microsoft.EntityFrameworkCore;
using OrderHub.Data;
using OrderHub.Models;
using OrderHub.Models.DTOs;
using OrderHub.Models.Exceptions;

namespace OrderHub.Services;

public class CategoryService : ICategoryService
{
    private readonly OrderHubDbContext _dbContext;

    public CategoryService(OrderHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(
                c.Id,
                c.Name,
                c.Description,
                c.Products.Count,
                c.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryResponse(
                c.Id,
                c.Name,
                c.Description,
                c.Products.Count,
                c.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return category ?? throw new NotFoundException($"Category with id {id} was not found.");
    }

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        var exists = await _dbContext.Categories.AnyAsync(c => c.Name == normalizedName, cancellationToken);
        if (exists)
        {
            throw new BusinessValidationException($"A category named '{normalizedName}' already exists.");
        }

        var category = new Category
        {
            Name = normalizedName,
            Description = request.Description?.Trim()
        };

        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CategoryResponse(category.Id, category.Name, category.Description, 0, category.CreatedAtUtc);
    }

    public async Task<CategoryResponse> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Category with id {id} was not found.");

        var normalizedName = request.Name.Trim();
        var duplicate = await _dbContext.Categories
            .AnyAsync(c => c.Id != id && c.Name == normalizedName, cancellationToken);
        if (duplicate)
        {
            throw new BusinessValidationException($"A category named '{normalizedName}' already exists.");
        }

        category.Name = normalizedName;
        category.Description = request.Description?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CategoryResponse(category.Id, category.Name, category.Description, category.Products.Count, category.CreatedAtUtc);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Category with id {id} was not found.");

        if (category.Products.Count > 0)
        {
            throw new BusinessValidationException("Cannot delete a category that still has assigned products.");
        }

        _dbContext.Categories.Remove(category);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
