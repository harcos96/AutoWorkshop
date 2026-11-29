using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Tests.TestDoubles;

namespace AutoWorkshop.Tests.Services;

// Munkaóra-becslés egységtesztek: minden kategória, járműkor, súlyosság és leterheltségi határérték
public sealed class WorkHourEstimatorTests
{
    private const int ReferenceYear = 2026;

    private static WorkHourEstimator CreateEstimator(int year = ReferenceYear) =>
        new(new FixedTimeProvider(year));

    [Fact]
    public void NullTimeProvider_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        TimeProvider? timeProvider = null;

        // Act
        Action act = () => _ = new WorkHourEstimator(timeProvider!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Theory]
    [InlineData(RepairCategory.Bodywork, 3.0)]
    [InlineData(RepairCategory.Engine, 8.0)]
    [InlineData(RepairCategory.Suspension, 6.0)]
    [InlineData(RepairCategory.Brakes, 4.0)]
    public void AllCategoriesWithNeutralWeights_Estimate_ReturnsCategoryBaseHours(
        RepairCategory category,
        decimal expectedHours)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();
        int manufactureYear = ReferenceYear - 5; // age 5 -> weight 1.0
        const int severity = 10;                 // weight 1.0
        const int activeJobCount = 0;            // weight 1.0

        // Act
        decimal result = sut.Estimate(category, manufactureYear, severity, activeJobCount);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Theory]
    [InlineData(0, 4.0)]    // [0, 5)  -> 0.5 * 8
    [InlineData(4, 4.0)]    // [0, 5)  -> 0.5 * 8
    [InlineData(5, 8.0)]    // [5, 10) -> 1.0 * 8
    [InlineData(9, 8.0)]    // [5, 10) -> 1.0 * 8
    [InlineData(10, 12.0)]  // [10,20) -> 1.5 * 8
    [InlineData(19, 12.0)]  // [10,20) -> 1.5 * 8
    [InlineData(20, 16.0)]  // >= 20   -> 2.0 * 8
    [InlineData(35, 16.0)]  // >= 20   -> 2.0 * 8
    [InlineData(126, 16.0)] // year 1900 (minimum allowed) -> 2.0 * 8
    public void VehicleAgeBracketsAndBoundaries_Estimate_AppliesExactAgeWeight(
        int vehicleAge,
        decimal expectedHours)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();
        int manufactureYear = ReferenceYear - vehicleAge;

        // Act
        decimal result = sut.Estimate(RepairCategory.Engine, manufactureYear, severity: 10, activeJobCount: 0);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Theory]
    [InlineData(1, 1.6)]  // 0.2 * 8
    [InlineData(2, 1.6)]  // 0.2 * 8
    [InlineData(3, 3.2)]  // 0.4 * 8
    [InlineData(4, 3.2)]  // 0.4 * 8
    [InlineData(5, 4.8)]  // 0.6 * 8
    [InlineData(6, 4.8)]  // 0.6 * 8
    [InlineData(7, 4.8)]  // 0.6 * 8
    [InlineData(8, 6.4)]  // 0.8 * 8
    [InlineData(9, 6.4)]  // 0.8 * 8
    [InlineData(10, 8.0)] // 1.0 * 8
    public void AllSeverityLevels_Estimate_AppliesExactSeverityWeight(
        int severity,
        decimal expectedHours)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();
        int manufactureYear = ReferenceYear - 5; // weight 1.0

        // Act
        decimal result = sut.Estimate(RepairCategory.Engine, manufactureYear, severity, activeJobCount: 0);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Theory]
    [InlineData(0, 8.0)]   // [0, 2) -> 1.0 * 8
    [InlineData(1, 8.0)]   // [0, 2) -> 1.0 * 8
    [InlineData(2, 9.6)]   // [2, 5) -> 1.2 * 8
    [InlineData(4, 9.6)]   // [2, 5) -> 1.2 * 8
    [InlineData(5, 11.2)]  // [5, 7) -> 1.4 * 8
    [InlineData(6, 11.2)]  // [5, 7) -> 1.4 * 8
    [InlineData(7, 16.0)]  // >= 7   -> 2.0 * 8
    [InlineData(15, 16.0)] // >= 7   -> 2.0 * 8
    public void WorkloadBracketsAndBoundaries_Estimate_AppliesExactWorkloadWeight(
        int activeJobCount,
        decimal expectedHours)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();
        int manufactureYear = ReferenceYear - 5; // weight 1.0

        // Act
        decimal result = sut.Estimate(RepairCategory.Engine, manufactureYear, severity: 10, activeJobCount);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Theory]
    [InlineData(RepairCategory.Bodywork, 2024, 1, 0, 0.30)]    // 3 * 0.5 * 0.2 * 1.0
    [InlineData(RepairCategory.Bodywork, 2023, 2, 3, 0.36)]    // 3 * 0.5 * 0.2 * 1.2
    [InlineData(RepairCategory.Bodywork, 2012, 6, 5, 3.78)]    // 3 * 1.5 * 0.6 * 1.4
    [InlineData(RepairCategory.Brakes, 2018, 4, 2, 1.92)]      // 4 * 1.0 * 0.4 * 1.2
    [InlineData(RepairCategory.Suspension, 2014, 8, 6, 10.08)] // 6 * 1.5 * 0.8 * 1.4
    [InlineData(RepairCategory.Engine, 2001, 10, 9, 32.00)]    // 8 * 2.0 * 1.0 * 2.0
    public void CombinedFactors_Estimate_ReturnsExactRoundedHours(
        RepairCategory category,
        int manufactureYear,
        int severity,
        int activeJobCount,
        decimal expectedHours)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();

        // Act
        decimal result = sut.Estimate(category, manufactureYear, severity, activeJobCount);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Fact]
    public void YearCrossesAgeBracket_Estimate_UsesInjectedTimeProvider()
    {
        // Arrange
        WorkHourEstimator estimatorIn2025 = CreateEstimator(year: 2025);
        WorkHourEstimator estimatorIn2026 = CreateEstimator(year: 2026);
        const int manufactureYear = 2021;

        // Act
        decimal estimateAtAge4 = estimatorIn2025.Estimate(RepairCategory.Brakes, manufactureYear, severity: 10, activeJobCount: 0);
        decimal estimateAtAge5 = estimatorIn2026.Estimate(RepairCategory.Brakes, manufactureYear, severity: 10, activeJobCount: 0);

        // Assert
        Assert.Equal(2.0m, estimateAtAge4); // 4 * 0.5 * 1.0 * 1.0
        Assert.Equal(4.0m, estimateAtAge5); // 4 * 1.0 * 1.0 * 1.0
    }

    [Theory]
    [InlineData((RepairCategory)(-1))]
    [InlineData((RepairCategory)99)]
    public void UndefinedCategory_Estimate_ThrowsDomainValidationException(RepairCategory invalidCategory)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();

        // Act
        DomainValidationException ex = Assert.Throws<DomainValidationException>(
            () => sut.Estimate(invalidCategory, 2020, 5, 1));

        // Assert
        Assert.Contains("Category", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(1899)]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(ReferenceYear + 1)]
    [InlineData(ReferenceYear + 25)]
    public void OutOfRangeOrFutureManufactureYear_Estimate_ThrowsDomainValidationException(int invalidYear)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();

        // Act
        DomainValidationException ex = Assert.Throws<DomainValidationException>(
            () => sut.Estimate(RepairCategory.Engine, invalidYear, 5, 1));

        // Assert
        Assert.Contains("ManufactureYear", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(100)]
    public void OutOfRangeSeverity_Estimate_ThrowsDomainValidationException(int invalidSeverity)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();

        // Act
        DomainValidationException ex = Assert.Throws<DomainValidationException>(
            () => sut.Estimate(RepairCategory.Engine, 2020, invalidSeverity, 1));

        // Assert
        Assert.Contains("Severity", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-42)]
    public void NegativeActiveJobCount_Estimate_ThrowsDomainValidationException(int negativeCount)
    {
        // Arrange
        WorkHourEstimator sut = CreateEstimator();

        // Act
        DomainValidationException ex = Assert.Throws<DomainValidationException>(
            () => sut.Estimate(RepairCategory.Engine, 2020, 5, negativeCount));

        // Assert
        Assert.Contains("ActiveJobCount", ex.Errors.Keys);
    }
}
