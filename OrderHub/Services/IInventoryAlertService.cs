using OrderHub.Models.DTOs;

namespace OrderHub.Services;

public interface IInventoryAlertService
{
    Task<IReadOnlyList<LowStockProductResponse>> GetLowStockProductsAsync(int? threshold = null, CancellationToken cancellationToken = default);
}
