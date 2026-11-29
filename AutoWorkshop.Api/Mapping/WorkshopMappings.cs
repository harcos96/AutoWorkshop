using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.RepairJobs;

namespace AutoWorkshop.Api.Mapping;

// Entitás -> DTO átalakító metódusok (egyszerű, direkt leképezés)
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
