using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.RepairJobs;

namespace AutoWorkshop.Api.Mapping;

/// <summary>
/// Explicit, reflection-free mapping extensions between domain entities and public DTO contracts.
/// </summary>
public static class WorkshopMappings
{
    public static CustomerDto ToDto(this Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return new CustomerDto(
            customer.Id,
            customer.FullName,
            customer.Address,
            customer.Email);
    }

    public static RepairJobDto ToDto(
        this RepairJob job,
        decimal estimatedHours,
        string? fallbackCustomerName = null)
    {
        ArgumentNullException.ThrowIfNull(job);

        string customerName = job.Customer?.FullName ?? fallbackCustomerName ?? string.Empty;

        return new RepairJobDto(
            job.Id,
            job.CustomerId,
            customerName,
            job.LicensePlate,
            job.ManufactureYear,
            job.Category,
            job.IssueDescription,
            job.Severity,
            job.RepairLog,
            job.Status,
            estimatedHours);
    }
}
