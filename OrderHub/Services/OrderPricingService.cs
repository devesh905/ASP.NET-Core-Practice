using Microsoft.Extensions.Options;
using OrderHub.Models.Configuration;
using OrderHub.Models.Exceptions;

namespace OrderHub.Services;

public class OrderPricingService : IOrderPricingService
{
    private readonly OrderSettings _settings;
    private decimal _discountRate;
    private string? _discountReason;

    public OrderPricingService(IOptions<OrderSettings> settings)
    {
        _settings = settings.Value;
    }

    public void ApplyPromotion(string? promoCode, int totalQuantity)
    {
        if (!string.IsNullOrWhiteSpace(promoCode))
        {
            var code = promoCode.Trim().ToUpperInvariant();
            switch (code)
            {
                case "SAVE10":
                    _discountRate = 0.10m;
                    _discountReason = "Promo SAVE10 (10% off)";
                    break;
                case "VIP20":
                    _discountRate = 0.20m;
                    _discountReason = "Promo VIP20 (20% off)";
                    break;
                default:
                    throw new BusinessValidationException($"Promo code '{code}' is not recognized.");
            }

            return;
        }

        if (totalQuantity >= 5)
        {
            _discountRate = 0.05m;
            _discountReason = "Bulk Order (5% off)";
        }
    }

    public PricingBreakdown CalculateTotals(decimal subtotal)
    {
        var discountAmount = Math.Round(subtotal * _discountRate, 2, MidpointRounding.AwayFromZero);
        var discountedSubtotal = subtotal - discountAmount;
        var taxAmount = Math.Round(discountedSubtotal * _settings.TaxRate, 2, MidpointRounding.AwayFromZero);

        var shippingFee = _settings.FreeShippingThreshold > 0 && discountedSubtotal >= _settings.FreeShippingThreshold
            ? 0m
            : _settings.ShippingFee;

        var totalAmount = discountedSubtotal + taxAmount + shippingFee;

        return new PricingBreakdown(
            subtotal,
            discountAmount,
            taxAmount,
            shippingFee,
            totalAmount,
            _discountReason);
    }
}
