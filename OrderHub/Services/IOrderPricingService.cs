namespace OrderHub.Services;

public record PricingBreakdown(
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingFee,
    decimal TotalAmount,
    string? AppliedDiscountNote);

public interface IOrderPricingService
{
    void ApplyPromotion(string? promoCode, int totalQuantity);
    PricingBreakdown CalculateTotals(decimal subtotal);
}
