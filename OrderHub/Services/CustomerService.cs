using Microsoft.EntityFrameworkCore;
using OrderHub.Data;
using OrderHub.Models;
using OrderHub.Models.DTOs;
using OrderHub.Models.Exceptions;

namespace OrderHub.Services;

public class CustomerService : ICustomerService
{
    private readonly OrderHubDbContext _dbContext;

    public CustomerService(OrderHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new CustomerResponse(
                c.Id,
                c.FullName,
                c.Email,
                c.PhoneNumber,
                c.ShippingAddress,
                c.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(
                c.Id,
                c.FullName,
                c.Email,
                c.PhoneNumber,
                c.ShippingAddress,
                c.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return customer ?? throw new NotFoundException($"Customer with id {id} was not found.");
    }

    public async Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _dbContext.Customers.AnyAsync(c => c.Email == normalizedEmail, cancellationToken);
        if (exists)
        {
            throw new BusinessValidationException($"A customer with email '{normalizedEmail}' already exists.");
        }

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = request.PhoneNumber?.Trim(),
            ShippingAddress = request.ShippingAddress.Trim()
        };

        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.PhoneNumber,
            customer.ShippingAddress,
            customer.CreatedAtUtc);
    }

    public async Task<CustomerResponse> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Customer with id {id} was not found.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var duplicate = await _dbContext.Customers
            .AnyAsync(c => c.Id != id && c.Email == normalizedEmail, cancellationToken);
        if (duplicate)
        {
            throw new BusinessValidationException($"A customer with email '{normalizedEmail}' already exists.");
        }

        customer.FullName = request.FullName.Trim();
        customer.Email = normalizedEmail;
        customer.PhoneNumber = request.PhoneNumber?.Trim();
        customer.ShippingAddress = request.ShippingAddress.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.PhoneNumber,
            customer.ShippingAddress,
            customer.CreatedAtUtc);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers
            .Include(c => c.Orders)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Customer with id {id} was not found.");

        if (customer.Orders.Count > 0)
        {
            throw new BusinessValidationException("Cannot delete a customer with existing order history.");
        }

        _dbContext.Customers.Remove(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
