using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Contracts.RepairJobs;

/// <summary>
/// Read model representing a workshop repair job including its customer name and dynamic hour estimate.
/// </summary>
public sealed record RepairJobDto(
    int Id,
    int CustomerId,
    string CustomerName,
    string LicensePlate,
    int ManufactureYear,
    RepairCategory Category,
    string IssueDescription,
    int Severity,
    string? RepairLog,
    RepairStatus Status,
    decimal EstimatedHours);
