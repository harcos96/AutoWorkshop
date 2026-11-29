using AutoWorkshop.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Api.Data;

// EF Core adatbázis-kontextus (SQLite) – innen érjük el az Ügyfelek és Munkák táblát
public sealed class WorkshopDbContext(DbContextOptions<WorkshopDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<RepairJob> RepairJobs => Set<RepairJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Automatikusan betölti a Configurations mappából a Fluent API beállításokat
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WorkshopDbContext).Assembly);
    }
}
