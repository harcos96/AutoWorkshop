using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Api.Domain.Entities;

/// <summary>
/// Persisted workshop repair job linked to an existing <see cref="Customer"/>.
/// </summary>
public class RepairJob
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer? Customer { get; set; }

    public string LicensePlate { get; set; } = string.Empty;

    public int ManufactureYear { get; set; }

    public RepairCategory Category { get; set; }

    public string IssueDescription { get; set; } = string.Empty;

    public int Severity { get; set; }

    public string? RepairLog { get; set; }

    public RepairStatus Status { get; set; } = RepairStatus.Registered;
}
