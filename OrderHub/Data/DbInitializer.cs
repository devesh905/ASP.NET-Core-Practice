using Microsoft.EntityFrameworkCore;
using OrderHub.Models;

namespace OrderHub.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OrderHubDbContext>();

        await context.Database.EnsureCreatedAsync();

        if (await context.Categories.AnyAsync())
        {
            return;
        }

        var categories = new List<Category>
        {
            new() { Name = "Electronics", Description = "Laptops, monitors, and audio hardware" },
            new() { Name = "Peripherals", Description = "Keyboards, mice, and docking stations" },
            new() { Name = "Office Furniture", Description = "Ergonomic chairs and standing desks" },
            new() { Name = "Accessories", Description = "Cables, stands, and desk organizers" }
        };

        await context.Categories.AddRangeAsync(categories);
        await context.SaveChangesAsync();

        var products = new List<Product>
        {
            new()
            {
                Sku = "ELC-MON-27",
                Name = "27-Inch 4K IPS Monitor",
                Description = "USB-C 90W power delivery studio monitor",
                UnitPrice = 429.99m,
                StockQuantity = 18,
                CategoryId = categories[0].Id
            },
            new()
            {
                Sku = "ELC-HDP-01",
                Name = "Wireless Noise-Cancelling Headphones",
                Description = "Over-ear Bluetooth 5.3 ANC headset",
                UnitPrice = 199.50m,
                StockQuantity = 3,
                CategoryId = categories[0].Id
            },
            new()
            {
                Sku = "PER-KBD-75",
                Name = "Mechanical Keyboard 75%",
                Description = "Hot-swappable tactile switches with aluminum frame",
                UnitPrice = 129.00m,
                StockQuantity = 25,
                CategoryId = categories[1].Id
            },
            new()
            {
                Sku = "PER-MOU-MX",
                Name = "Ergonomic Wireless Mouse",
                Description = "Dual-mode Bluetooth and 2.4GHz vertical mouse",
                UnitPrice = 69.99m,
                StockQuantity = 40,
                CategoryId = categories[1].Id
            },
            new()
            {
                Sku = "PER-DCK-TB4",
                Name = "Thunderbolt 4 Docking Station",
                Description = "11-port aluminum workstation dock",
                UnitPrice = 249.00m,
                StockQuantity = 2,
                CategoryId = categories[1].Id
            },
            new()
            {
                Sku = "FUR-CHR-02",
                Name = "Mesh Ergonomic Task Chair",
                Description = "Adjustable lumbar support and 4D armrests",
                UnitPrice = 349.00m,
                StockQuantity = 10,
                CategoryId = categories[2].Id
            },
            new()
            {
                Sku = "ACC-STD-AL",
                Name = "Aluminum Laptop Stand",
                Description = "Foldable ventilated desk riser",
                UnitPrice = 39.99m,
                StockQuantity = 50,
                CategoryId = categories[3].Id
            },
            new()
            {
                Sku = "ACC-CBL-USBC",
                Name = "Braided USB-C 100W Cable (2m)",
                Description = "High-speed power and display cable",
                UnitPrice = 18.50m,
                StockQuantity = 4,
                CategoryId = categories[3].Id
            }
        };

        await context.Products.AddRangeAsync(products);
        await context.SaveChangesAsync();

        var customers = new List<Customer>
        {
            new()
            {
                FullName = "Alice Johnson",
                Email = "alice.johnson@example.com",
                PhoneNumber = "+1-555-0101",
                ShippingAddress = "742 Evergreen Terrace, Austin, TX 78701"
            },
            new()
            {
                FullName = "Marcus Chen",
                Email = "marcus.chen@example.com",
                PhoneNumber = "+1-555-0142",
                ShippingAddress = "1850 Market Street, San Francisco, CA 94102"
            },
            new()
            {
                FullName = "Priya Nair",
                Email = "priya.nair@example.com",
                PhoneNumber = "+1-555-0198",
                ShippingAddress = "410 Pine Street, Seattle, WA 98101"
            }
        };

        await context.Customers.AddRangeAsync(customers);
        await context.SaveChangesAsync();

        var orders = new List<Order>
        {
            new()
            {
                OrderNumber = "ORD-20261125-0001",
                CustomerId = customers[0].Id,
                Status = OrderStatus.Delivered,
                Subtotal = 198.99m,
                DiscountAmount = 0m,
                TaxAmount = 15.92m,
                ShippingFee = 0m,
                TotalAmount = 214.91m,
                OrderedAtUtc = DateTime.UtcNow.AddDays(-6),
                Items = new List<OrderItem>
                {
                    new()
                    {
                        ProductId = products[2].Id,
                        Quantity = 1,
                        UnitPrice = 129.00m,
                        LineTotal = 129.00m
                    },
                    new()
                    {
                        ProductId = products[3].Id,
                        Quantity = 1,
                        UnitPrice = 69.99m,
                        LineTotal = 69.99m
                    }
                }
            },
            new()
            {
                OrderNumber = "ORD-20261128-0002",
                CustomerId = customers[1].Id,
                Status = OrderStatus.Confirmed,
                Subtotal = 58.49m,
                DiscountAmount = 0m,
                TaxAmount = 4.68m,
                ShippingFee = 9.99m,
                TotalAmount = 73.16m,
                OrderedAtUtc = DateTime.UtcNow.AddDays(-3),
                Items = new List<OrderItem>
                {
                    new()
                    {
                        ProductId = products[6].Id,
                        Quantity = 1,
                        UnitPrice = 39.99m,
                        LineTotal = 39.99m
                    },
                    new()
                    {
                        ProductId = products[7].Id,
                        Quantity = 1,
                        UnitPrice = 18.50m,
                        LineTotal = 18.50m
                    }
                }
            }
        };

        await context.Orders.AddRangeAsync(orders);
        await context.SaveChangesAsync();

        logger.LogInformation("Database seeded with {CategoryCount} categories, {ProductCount} products, {CustomerCount} customers, and {OrderCount} orders.",
            categories.Count, products.Count, customers.Count, orders.Count);
    }
}
