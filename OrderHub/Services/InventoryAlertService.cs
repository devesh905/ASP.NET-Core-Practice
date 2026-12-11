using Microsoft.EntityFrameworkCore;
using OrderHub.Data;
using OrderHub.Models.DTOs;

namespace OrderHub.Services;

public class InventoryAlertService : IInventoryAlertService
{
    private const int DefaultThreshold = 5;
    private readonly IServiceProvider _serviceProvider;

    public InventoryAlertService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<IReadOnlyList<LowStockProductResponse>> GetLowStockProductsAsync(int? threshold = null, CancellationToken cancellationToken = default)
    {
        var effectiveThreshold = threshold ?? DefaultThreshold;
        var dbContext = _serviceProvider.GetRequiredService<OrderHubDbContext>();

        return await dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive && p.StockQuantity <= effectiveThreshold)
            .OrderBy(p => p.StockQuantity)
            .ThenBy(p => p.Name)
            .Select(p => new LowStockProductResponse(
                p.Id,
                p.Sku,
                p.Name,
                p.StockQuantity,
                p.Category.Name))
            .ToListAsync(cancellationToken);
    }
}
