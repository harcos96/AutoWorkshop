using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Contracts.RepairJobs;

// Munka válaszmodell: benne van az ügyfél neve és a dinamikusan számolt munkaóra is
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
