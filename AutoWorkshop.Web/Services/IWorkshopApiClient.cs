using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.RepairJobs;

namespace AutoWorkshop.Web.Services;

/// <summary>
/// Typed HTTP client contract for communicating with the AutoWorkshop REST API.
/// </summary>
public interface IWorkshopApiClient
{
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default);

    Task<CustomerDto> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RepairJobDto>> GetCustomerRepairJobsAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    Task<CustomerDto> CreateCustomerAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomerDto> UpdateCustomerAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteCustomerAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RepairJobDto>> GetRepairJobsAsync(CancellationToken cancellationToken = default);

    Task<RepairJobDto> GetRepairJobByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<RepairJobDto> CreateRepairJobAsync(
        CreateRepairJobRequest request,
        CancellationToken cancellationToken = default);

    Task<RepairJobDto> UpdateRepairJobAsync(
        int id,
        UpdateRepairJobRequest request,
        CancellationToken cancellationToken = default);

    Task<RepairJobDto> UpdateRepairJobStatusAsync(
        int id,
        UpdateRepairJobStatusRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteRepairJobAsync(int id, CancellationToken cancellationToken = default);
}
