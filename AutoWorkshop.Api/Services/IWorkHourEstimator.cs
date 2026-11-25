using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Api.Services;

/// <summary>
/// Calculates estimated repair work hours from category, vehicle age, severity,
/// and current active workshop workload.
/// </summary>
public interface IWorkHourEstimator
{
    decimal Estimate(
        RepairCategory category,
        int manufactureYear,
        int severity,
        int activeJobCount);
}
