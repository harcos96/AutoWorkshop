using AutoWorkshop.Api.Domain.Entities;

namespace AutoWorkshop.Api.Repositories;

/// <summary>
/// Data access contract for workshop repair jobs, including customer-scoped queries
/// and active workload counting.
/// </summary>
public interface IRepairJobRepository
{
    Task<IReadOnlyList<RepairJob>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<RepairJob?> GetByIdAsync(
        int id,
        bool asNoTracking = false,
        bool includeCustomer = true,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RepairJob>> GetByCustomerIdAsync(int customerId, CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    Task<RepairJob> AddAsync(RepairJob repairJob, CancellationToken cancellationToken = default);

    Task UpdateAsync(RepairJob repairJob, CancellationToken cancellationToken = default);

    Task DeleteAsync(RepairJob repairJob, CancellationToken cancellationToken = default);
}
