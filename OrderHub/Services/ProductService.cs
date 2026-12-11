using Microsoft.EntityFrameworkCore;
using OrderHub.Data;
using OrderHub.Models;
using OrderHub.Models.DTOs;
using OrderHub.Models.Exceptions;

namespace OrderHub.Services;

public class ProductService : IProductService
{
    private readonly OrderHubDbContext _dbContext;

    public ProductService(OrderHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(int? categoryId = null, bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(p => p.IsActive);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductResponse(
                p.Id,
                p.Sku,
                p.Name,
                p.Description,
                p.UnitPrice,
                p.StockQuantity,
                p.IsActive,
                p.CategoryId,
                p.Category.Name,
                p.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductResponse(
                p.Id,
                p.Sku,
                p.Name,
                p.Description,
                p.UnitPrice,
                p.StockQuantity,
                p.IsActive,
                p.CategoryId,
                p.Category.Name,
                p.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return product ?? throw new NotFoundException($"Product with id {id} was not found.");
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with id {request.CategoryId} was not found.");

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        var skuExists = await _dbContext.Products.AnyAsync(p => p.Sku == normalizedSku, cancellationToken);
        if (skuExists)
        {
            throw new BusinessValidationException($"A product with SKU '{normalizedSku}' already exists.");
        }

        var product = new Product
        {
            Sku = normalizedSku,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            UnitPrice = request.UnitPrice,
            StockQuantity = request.StockQuantity,
            CategoryId = category.Id,
            IsActive = true
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProductResponse(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.UnitPrice,
            product.StockQuantity,
            product.IsActive,
            product.CategoryId,
            category.Name,
            product.CreatedAtUtc);
    }

    public async Task<ProductResponse> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Product with id {id} was not found.");

        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with id {request.CategoryId} was not found.");

        product.Name = request.Name.Trim();
        product.Description = request.Description?.Trim();
        product.UnitPrice = request.UnitPrice;
        product.StockQuantity = request.StockQuantity;
        product.IsActive = request.IsActive;
        product.CategoryId = category.Id;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProductResponse(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.UnitPrice,
            product.StockQuantity,
            product.IsActive,
            product.CategoryId,
            category.Name,
            product.CreatedAtUtc);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Product with id {id} was not found.");

        var hasOrders = await _dbContext.OrderItems.AnyAsync(oi => oi.ProductId == id, cancellationToken);
        if (hasOrders)
        {
            product.IsActive = false;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
