using AutoWorkshop.Api.Controllers;
using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace AutoWorkshop.Tests.Controllers;

// Ügyfél kontroller tesztek (HTTP válaszok és service delegálás ellenőrzése)
public sealed class CustomersControllerTests
{
    private readonly ICustomerService _customerService = Substitute.For<ICustomerService>();
    private readonly IRepairJobService _repairJobService = Substitute.For<IRepairJobService>();

    private CustomersController CreateSut() => new(_customerService, _repairJobService);

    [Fact]
    public async Task ExistingCustomers_GetAll_ReturnsOkWithCustomers()
    {
        // Arrange
        IReadOnlyList<CustomerDto> customers =
        [
            new CustomerDto(1, "Kovács Péter", "Debrecen", "kovacs@pelda.hu")
        ];
        _customerService.GetAllAsync(Arg.Any<CancellationToken>()).Returns(customers);
        CustomersController sut = CreateSut();

        // Act
        ActionResult<IReadOnlyList<CustomerDto>> response = await sut.GetAll(CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(customers, ok.Value);
    }

    [Fact]
    public async Task ExistingCustomer_GetById_ReturnsOkWithCustomer()
    {
        // Arrange
        CustomerDto customer = new(5, "Szabó Anna", "Budapest", "szabo@pelda.hu");
        _customerService.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(customer);
        CustomersController sut = CreateSut();

        // Act
        ActionResult<CustomerDto> response = await sut.GetById(5, CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(customer, ok.Value);
    }

    [Fact]
    public async Task ExistingCustomer_GetRepairJobs_DelegatesToRepairJobServiceAndReturnsOk()
    {
        // Arrange
        IReadOnlyList<RepairJobDto> jobs =
        [
            new RepairJobDto(10, 5, "Szabó Anna", "ABC-123", 2020, RepairCategory.Brakes, "Fék", 5, null, RepairStatus.Registered, 2.40m)
        ];
        _repairJobService.GetByCustomerIdAsync(5, Arg.Any<CancellationToken>()).Returns(jobs);
        CustomersController sut = CreateSut();

        // Act
        ActionResult<IReadOnlyList<RepairJobDto>> response = await sut.GetRepairJobs(5, CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(jobs, ok.Value);
        await _repairJobService.Received(1).GetByCustomerIdAsync(5, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ValidRequest_Create_ReturnsCreatedAtActionWithGetByIdRoute()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "Tóth Bence",
            Address = "Szeged",
            Email = "toth@pelda.hu"
        };
        CustomerDto created = new(42, "Tóth Bence", "Szeged", "toth@pelda.hu");
        _customerService.CreateAsync(request, Arg.Any<CancellationToken>()).Returns(created);
        CustomersController sut = CreateSut();

        // Act
        ActionResult<CustomerDto> response = await sut.Create(request, CancellationToken.None);

        // Assert
        CreatedAtActionResult createdResult = Assert.IsType<CreatedAtActionResult>(response.Result);
        Assert.Equal(nameof(CustomersController.GetById), createdResult.ActionName);
        Assert.Equal(42, createdResult.RouteValues?["id"]);
        Assert.Equal(created, createdResult.Value);
    }

    [Fact]
    public async Task ValidRequest_Update_ReturnsOkWithUpdatedCustomer()
    {
        // Arrange
        UpdateCustomerRequest request = new()
        {
            FullName = "Tóth Bence",
            Address = "Győr",
            Email = "toth@pelda.hu"
        };
        CustomerDto updated = new(7, "Tóth Bence", "Győr", "toth@pelda.hu");
        _customerService.UpdateAsync(7, request, Arg.Any<CancellationToken>()).Returns(updated);
        CustomersController sut = CreateSut();

        // Act
        ActionResult<CustomerDto> response = await sut.Update(7, request, CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(updated, ok.Value);
    }

    [Fact]
    public async Task ExistingCustomer_Delete_DelegatesToServiceAndReturnsNoContent()
    {
        // Arrange
        CustomersController sut = CreateSut();

        // Act
        IActionResult response = await sut.Delete(9, CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(response);
        await _customerService.Received(1).DeleteAsync(9, Arg.Any<CancellationToken>());
    }
}
