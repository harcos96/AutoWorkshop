using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Mapping;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;

namespace AutoWorkshop.Tests.Mapping;

// Entitás -> DTO leképezés tesztjei (null ellenőrzések és ügyfélnév fallback sorrend)
public sealed class WorkshopMappingsTests
{
    [Fact]
    public void NullCustomer_ToDto_ThrowsArgumentNullException()
    {
        // Arrange
        Customer? customer = null;

        // Act
        Action act = () => _ = customer!.ToDto();

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void ValidCustomer_ToDto_MapsAllProperties()
    {
        // Arrange
        Customer customer = new()
        {
            Id = 12,
            FullName = "Kovács Péter",
            Address = "4024 Debrecen, Piac u. 10.",
            Email = "kovacs@pelda.hu"
        };

        // Act
        CustomerDto dto = customer.ToDto();

        // Assert
        Assert.Equal(new CustomerDto(12, "Kovács Péter", "4024 Debrecen, Piac u. 10.", "kovacs@pelda.hu"), dto);
    }

    [Fact]
    public void NullRepairJob_ToDto_ThrowsArgumentNullException()
    {
        // Arrange
        RepairJob? job = null;

        // Act
        Action act = () => _ = job!.ToDto(2.50m);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void JobWithCustomerNavigation_ToDto_PrefersNavigationFullNameOverFallback()
    {
        // Arrange
        RepairJob job = new()
        {
            Id = 5,
            CustomerId = 1,
            Customer = new Customer { Id = 1, FullName = "Navigált Ügyfél" },
            LicensePlate = "ABC-123",
            ManufactureYear = 2020,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fékbetét csere.",
            Severity = 5,
            RepairLog = "Kész.",
            Status = RepairStatus.Completed
        };

        // Act
        RepairJobDto dto = job.ToDto(3.60m, fallbackCustomerName: "Tartalék Ügyfél");

        // Assert
        Assert.Equal("Navigált Ügyfél", dto.CustomerName);
        Assert.Equal(3.60m, dto.EstimatedHours);
        Assert.Equal(RepairStatus.Completed, dto.Status);
    }

    [Fact]
    public void JobWithoutCustomerNavigationWithFallback_ToDto_UsesFallbackCustomerName()
    {
        // Arrange
        RepairJob job = new()
        {
            Id = 6,
            CustomerId = 2,
            Customer = null,
            LicensePlate = "AA BB-123",
            ManufactureYear = 2023,
            Category = RepairCategory.Engine,
            IssueDescription = "Olajcsere.",
            Severity = 2,
            Status = RepairStatus.Registered
        };

        // Act
        RepairJobDto dto = job.ToDto(0.80m, fallbackCustomerName: "Tartalék Ügyfél");

        // Assert
        Assert.Equal("Tartalék Ügyfél", dto.CustomerName);
        Assert.Equal(0.80m, dto.EstimatedHours);
    }

    [Fact]
    public void JobWithoutCustomerNavigationOrFallback_ToDto_UsesEmptyString()
    {
        // Arrange
        RepairJob job = new()
        {
            Id = 7,
            CustomerId = 3,
            Customer = null,
            LicensePlate = "XYZ-789",
            ManufactureYear = 2015,
            Category = RepairCategory.Suspension,
            IssueDescription = "Lengéscsillapító csere.",
            Severity = 7,
            Status = RepairStatus.InProgress
        };

        // Act
        RepairJobDto dto = job.ToDto(5.40m);

        // Assert
        Assert.Equal(string.Empty, dto.CustomerName);
    }
}
