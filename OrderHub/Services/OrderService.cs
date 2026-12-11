using Microsoft.EntityFrameworkCore;
using OrderHub.Data;
using OrderHub.Models;
using OrderHub.Models.DTOs;
using OrderHub.Models.Exceptions;

namespace OrderHub.Services;

public class OrderService : IOrderService
{
    private readonly OrderHubDbContext _dbContext;
    private readonly IOrderPricingService _pricingService;

    public OrderService(OrderHubDbContext dbContext, IOrderPricingService pricingService)
    {
        _dbContext = dbContext;
        _pricingService = pricingService;
    }

    public async Task<IReadOnlyList<OrderResponse>> GetAllAsync(int? customerId = null, OrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .AsQueryable();

        if (customerId.HasValue)
        {
            query = query.Where(o => o.CustomerId == customerId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var orders = await query
            .OrderByDescending(o => o.OrderedAtUtc)
            .ToListAsync(cancellationToken);

        return orders.Select(MapToResponse).ToList();
    }

    public async Task<OrderResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Order with id {id} was not found.");

        return MapToResponse(order);
    }

    public async Task<OrderResponse> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken)
            ?? throw new NotFoundException($"Customer with id {request.CustomerId} was not found.");

        var consolidatedItems = request.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var productIds = consolidatedItems.Select(i => i.ProductId).ToList();
        var products = await _dbContext.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var orderItems = new List<OrderItem>();
        decimal subtotal = 0m;
        int totalQuantity = 0;

        foreach (var item in consolidatedItems)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                throw new NotFoundException($"Product with id {item.ProductId} was not found.");
            }

            if (!product.IsActive)
            {
                throw new BusinessValidationException($"Product '{product.Name}' is no longer available for purchase.");
            }

            if (product.StockQuantity < item.Quantity)
            {
                throw new InsufficientStockException(
                    $"Insufficient stock for '{product.Name}' (SKU: {product.Sku}). Requested: {item.Quantity}, Available: {product.StockQuantity}.");
            }

            product.StockQuantity -= item.Quantity;

            var lineTotal = product.UnitPrice * item.Quantity;
            subtotal += lineTotal;
            totalQuantity += item.Quantity;

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = item.Quantity,
                UnitPrice = product.UnitPrice,
                LineTotal = lineTotal
            });
        }

        _pricingService.ApplyPromotion(request.PromoCode, totalQuantity);
        var pricing = _pricingService.CalculateTotals(subtotal);

        var combinedNotes = string.Join(" | ",
            new[] { request.Notes?.Trim(), pricing.AppliedDiscountNote }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

        var order = new Order
        {
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            CustomerId = customer.Id,
            Customer = customer,
            Status = OrderStatus.Confirmed,
            Subtotal = pricing.Subtotal,
            DiscountAmount = pricing.DiscountAmount,
            TaxAmount = pricing.TaxAmount,
            ShippingFee = pricing.ShippingFee,
            TotalAmount = pricing.TotalAmount,
            PromoCode = request.PromoCode?.Trim().ToUpperInvariant(),
            Notes = string.IsNullOrWhiteSpace(combinedNotes) ? null : combinedNotes,
            OrderedAtUtc = DateTime.UtcNow,
            Items = orderItems
        };

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(order);
    }

    public async Task<OrderResponse> UpdateStatusAsync(int id, OrderStatus status, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Order with id {id} was not found.");

        order.Status = status;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(order);
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.OrderNumber,
            order.CustomerId,
            order.Customer.FullName,
            order.Status.ToString(),
            order.Subtotal,
            order.DiscountAmount,
            order.TaxAmount,
            order.ShippingFee,
            order.TotalAmount,
            order.PromoCode,
            order.Notes,
            order.OrderedAtUtc,
            order.Items.Select(i => new OrderItemResponse(
                i.ProductId,
                i.Product.Sku,
                i.Product.Name,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal)).ToList());
    }
}
