using OrderHub.Models;
using OrderHub.Models.DTOs;

namespace OrderHub.Services;

public interface IOrderService
{
    Task<IReadOnlyList<OrderResponse>> GetAllAsync(int? customerId = null, OrderStatus? status = null, CancellationToken cancellationToken = default);
    Task<OrderResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderResponse> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderResponse> UpdateStatusAsync(int id, OrderStatus status, CancellationToken cancellationToken = default);
}
