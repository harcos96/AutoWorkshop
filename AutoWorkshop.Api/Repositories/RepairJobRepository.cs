using AutoWorkshop.Api.Data;
using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Contracts.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Api.Repositories;

// Munkák EF Core SQLite adatelérése
public sealed class RepairJobRepository(WorkshopDbContext dbContext) : IRepairJobRepository
{
    public async Task<IReadOnlyList<RepairJob>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // Include betölti az ügyfelet egyetlen JOIN-nal (elkerüli az N+1 lekérdezést)
        return await dbContext.RepairJobs
            .AsNoTracking()
            .Include(job => job.Customer)
            .OrderByDescending(job => job.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<RepairJob?> GetByIdAsync(
        int id,
        bool asNoTracking = false,
        bool includeCustomer = true,
        CancellationToken cancellationToken = default)
    {
        IQueryable<RepairJob> query = dbContext.RepairJobs;

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        if (includeCustomer)
        {
            query = query.Include(job => job.Customer);
        }

        return await query.FirstOrDefaultAsync(job => job.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<RepairJob>> GetByCustomerIdAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.RepairJobs
            .AsNoTracking()
            .Include(job => job.Customer)
            .Where(job => job.CustomerId == customerId)
            .OrderByDescending(job => job.Id)
            .ToListAsync(cancellationToken);
    }

    // Megszámolja a még nem befejezett munkákat a dinamikus leterheltséghez
    public async Task<int> CountActiveAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.RepairJobs
            .AsNoTracking()
            .CountAsync(job => job.Status != RepairStatus.Completed, cancellationToken);
    }

    public async Task<RepairJob> AddAsync(RepairJob repairJob, CancellationToken cancellationToken = default)
    {
        await dbContext.RepairJobs.AddAsync(repairJob, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return repairJob;
    }

    public async Task UpdateAsync(RepairJob repairJob, CancellationToken cancellationToken = default)
    {
        if (dbContext.Entry(repairJob).State == EntityState.Detached)
        {
            dbContext.RepairJobs.Attach(repairJob);
            dbContext.Entry(repairJob).State = EntityState.Modified;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(RepairJob repairJob, CancellationToken cancellationToken = default)
    {
        dbContext.RepairJobs.Remove(repairJob);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
