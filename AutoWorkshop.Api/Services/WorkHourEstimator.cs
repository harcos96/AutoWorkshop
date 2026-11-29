using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.Validation;

namespace AutoWorkshop.Api.Services;

// Munkaóra-becslés képlete: alapóra * járműkor súly * súlyosság * aktuális leterheltség
public sealed class WorkHourEstimator : IWorkHourEstimator
{
    private readonly TimeProvider _timeProvider;

    public WorkHourEstimator(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
    }

    public decimal Estimate(
        RepairCategory category,
        int manufactureYear,
        int severity,
        int activeJobCount)
    {
        decimal baseHours = GetCategoryBaseHours(category);
        decimal ageWeight = GetAgeWeight(manufactureYear);
        decimal severityWeight = GetSeverityWeight(severity);
        decimal workloadWeight = GetWorkloadWeight(activeJobCount);

        // Decimal-t használunk a pontos kerekítéshez (2 tizedesjegy, felfelé kerekítés .xx5-nél)
        decimal rawHours = baseHours * ageWeight * severityWeight * workloadWeight;
        return Math.Round(rawHours, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal GetCategoryBaseHours(RepairCategory category) => category switch
    {
        RepairCategory.Bodywork => 3m,
        RepairCategory.Engine => 8m,
        RepairCategory.Suspension => 6m,
        RepairCategory.Brakes => 4m,
        _ => throw new DomainValidationException(
            "Category",
            "Érvényes munka kategória megadása kötelező.")
    };

    private decimal GetAgeWeight(int manufactureYear)
    {
        int currentYear = _timeProvider.GetUtcNow().Year;

        if (manufactureYear < ManufactureYearAttribute.MinYear || manufactureYear > currentYear)
        {
            throw new DomainValidationException(
                "ManufactureYear",
                $"A gyártási év {ManufactureYearAttribute.MinYear} és {currentYear} között lehet.");
        }

        int vehicleAge = currentYear - manufactureYear;

        return vehicleAge switch
        {
            < 5 => 0.5m,
            < 10 => 1.0m,
            < 20 => 1.5m,
            _ => 2.0m
        };
    }

    private static decimal GetSeverityWeight(int severity) => severity switch
    {
        >= 1 and <= 2 => 0.2m,
        >= 3 and <= 4 => 0.4m,
        >= 5 and <= 7 => 0.6m,
        >= 8 and <= 9 => 0.8m,
        10 => 1.0m,
        _ => throw new DomainValidationException(
            "Severity",
            "A hiba súlyossága 1 és 10 közötti egész szám lehet.")
    };

    private static decimal GetWorkloadWeight(int activeJobCount) => activeJobCount switch
    {
        < 0 => throw new DomainValidationException(
            "ActiveJobCount",
            "Az aktív munkák száma nem lehet negatív."),
        < 2 => 1.0m,
        < 5 => 1.2m,
        < 7 => 1.4m,
        _ => 2.0m
    };
}
