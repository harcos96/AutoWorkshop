using AutoWorkshop.Contracts.RepairJobs;

namespace AutoWorkshop.Api.Services;

// Javítási munkák üzleti logika interfész (CRUD, állapotváltás, munkaóra-becslés)
public interface IRepairJobService
{
    Task<IReadOnlyList<RepairJobDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<RepairJobDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RepairJobDto>> GetByCustomerIdAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    Task<RepairJobDto> CreateAsync(CreateRepairJobRequest request, CancellationToken cancellationToken = default);

    Task<RepairJobDto> UpdateAsync(int id, UpdateRepairJobRequest request, CancellationToken cancellationToken = default);

    Task<RepairJobDto> UpdateStatusAsync(
        int id,
        UpdateRepairJobStatusRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
