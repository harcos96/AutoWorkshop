using AutoWorkshop.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Api.Data;

/// <summary>
/// Entity Framework Core database context for the AutoWorkshop SQLite store.
/// </summary>
public sealed class WorkshopDbContext(DbContextOptions<WorkshopDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<RepairJob> RepairJobs => Set<RepairJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WorkshopDbContext).Assembly);
    }
}
