using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Api.Services;

// Munkaóra-becslő interfész (kategória, járműkor, súlyosság és aktív leterheltség alapján)
public interface IWorkHourEstimator
{
    decimal Estimate(
        RepairCategory category,
        int manufactureYear,
        int severity,
        int activeJobCount);
}
