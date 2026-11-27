using AutoWorkshop.Api.Data;
using AutoWorkshop.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Api.Repositories;

/// <summary>
/// EF Core SQLite implementation of <see cref="ICustomerRepository"/>.
/// </summary>
public sealed class CustomerRepository(WorkshopDbContext dbContext) : ICustomerRepository
{
    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.FullName)
            .ThenBy(customer => customer.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Customer?> GetByIdAsync(
        int id,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Customer> query = asNoTracking
            ? dbContext.Customers.AsNoTracking()
            : dbContext.Customers;

        return await query.FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Customers
            .AsNoTracking()
            .AnyAsync(customer => customer.Id == id, cancellationToken);
    }

    public async Task<Customer> AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        await dbContext.Customers.AddAsync(customer, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return customer;
    }

    public async Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        if (dbContext.Entry(customer).State == EntityState.Detached)
        {
            dbContext.Customers.Attach(customer);
            dbContext.Entry(customer).State = EntityState.Modified;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        dbContext.Customers.Remove(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
