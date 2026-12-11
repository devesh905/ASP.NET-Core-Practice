namespace OrderHub.Models.Configuration;

public class OrderSettings
{
    public decimal TaxRate { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal FreeShippingThreshold { get; set; }
    public int LowStockThreshold { get; set; } = 5;
}

public class AuthenticationSettings
{
    public string ApiKey { get; set; } = string.Empty;
}
