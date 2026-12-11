using System.ComponentModel.DataAnnotations;

namespace OrderHub.Models.DTOs;

public record CustomerResponse(
    int Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string ShippingAddress,
    DateTime CreatedAtUtc);

public record CreateCustomerRequest(
    [Required, MaxLength(150)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [MaxLength(30)] string? PhoneNumber,
    [Required, MaxLength(300)] string ShippingAddress);

public record UpdateCustomerRequest(
    [Required, MaxLength(150)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [MaxLength(30)] string? PhoneNumber,
    [Required, MaxLength(300)] string ShippingAddress);
