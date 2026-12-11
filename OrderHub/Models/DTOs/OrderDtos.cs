using System.ComponentModel.DataAnnotations;

namespace OrderHub.Models.DTOs;

public record PlaceOrderItemRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 10000)] int Quantity);

public record PlaceOrderRequest(
    [Range(1, int.MaxValue)] int CustomerId,
    [MaxLength(30)] string? PromoCode,
    [MaxLength(500)] string? Notes,
    [Required, MinLength(1)] List<PlaceOrderItemRequest> Items);

public record UpdateOrderStatusRequest(
    OrderStatus Status);

public record OrderItemResponse(
    int ProductId,
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record OrderResponse(
    int Id,
    string OrderNumber,
    int CustomerId,
    string CustomerName,
    string Status,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingFee,
    decimal TotalAmount,
    string? PromoCode,
    string? Notes,
    DateTime OrderedAtUtc,
    IReadOnlyList<OrderItemResponse> Items);
