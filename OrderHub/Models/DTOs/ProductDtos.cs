using System.ComponentModel.DataAnnotations;

namespace OrderHub.Models.DTOs;

public record ProductResponse(
    int Id,
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    int StockQuantity,
    bool IsActive,
    int CategoryId,
    string CategoryName,
    DateTime CreatedAtUtc);

public record LowStockProductResponse(
    int Id,
    string Sku,
    string Name,
    int StockQuantity,
    string CategoryName);

public record CreateProductRequest(
    [Required, MaxLength(50)] string Sku,
    [Required, MaxLength(150)] string Name,
    [MaxLength(1000)] string? Description,
    [Range(0.01, 1000000)] decimal UnitPrice,
    [Range(0, 1000000)] int StockQuantity,
    int CategoryId);

public record UpdateProductRequest(
    [Required, MaxLength(150)] string Name,
    [MaxLength(1000)] string? Description,
    [Range(0.01, 1000000)] decimal UnitPrice,
    [Range(0, 1000000)] int StockQuantity,
    bool IsActive,
    int CategoryId);
