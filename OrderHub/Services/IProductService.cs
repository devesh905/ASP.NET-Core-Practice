using OrderHub.Models.DTOs;

namespace OrderHub.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductResponse>> GetAllAsync(int? categoryId = null, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductResponse> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
