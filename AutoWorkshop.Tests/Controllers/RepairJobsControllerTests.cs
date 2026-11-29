using AutoWorkshop.Api.Controllers;
using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace AutoWorkshop.Tests.Controllers;

// Munka kontroller tesztek (HTTP válaszok, CreatedAtAction útvonal és PATCH delegálás)
public sealed class RepairJobsControllerTests
{
    private readonly IRepairJobService _repairJobService = Substitute.For<IRepairJobService>();

    private RepairJobsController CreateSut() => new(_repairJobService);

    private static RepairJobDto CreateDto(int id = 10) =>
        new(
            id,
            1,
            "Kovács Péter",
            "ABC-123",
            2020,
            RepairCategory.Brakes,
            "Első fékbetétek kopottak.",
            6,
            null,
            RepairStatus.Registered,
            2.40m);

    [Fact]
    public async Task ExistingJobs_GetAll_ReturnsOkWithJobs()
    {
        // Arrange
        IReadOnlyList<RepairJobDto> jobs = [CreateDto(1)];
        _repairJobService.GetAllAsync(Arg.Any<CancellationToken>()).Returns(jobs);
        RepairJobsController sut = CreateSut();

        // Act
        ActionResult<IReadOnlyList<RepairJobDto>> response = await sut.GetAll(CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Same(jobs, ok.Value);
    }

    [Fact]
    public async Task ExistingJob_GetById_ReturnsOkWithJob()
    {
        // Arrange
        RepairJobDto job = CreateDto(15);
        _repairJobService.GetByIdAsync(15, Arg.Any<CancellationToken>()).Returns(job);
        RepairJobsController sut = CreateSut();

        // Act
        ActionResult<RepairJobDto> response = await sut.GetById(15, CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(job, ok.Value);
    }

    [Fact]
    public async Task ValidRequest_Create_ReturnsCreatedAtActionWithGetByIdRoute()
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2020,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fékcsere",
            Severity = 6
        };
        RepairJobDto created = CreateDto(77);
        _repairJobService.CreateAsync(request, Arg.Any<CancellationToken>()).Returns(created);
        RepairJobsController sut = CreateSut();

        // Act
        ActionResult<RepairJobDto> response = await sut.Create(request, CancellationToken.None);

        // Assert
        CreatedAtActionResult createdResult = Assert.IsType<CreatedAtActionResult>(response.Result);
        Assert.Equal(nameof(RepairJobsController.GetById), createdResult.ActionName);
        Assert.Equal(77, createdResult.RouteValues?["id"]);
        Assert.Equal(created, createdResult.Value);
    }

    [Fact]
    public async Task ValidRequest_Update_ReturnsOkWithUpdatedJob()
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "AA BB-123",
            ManufactureYear = 2022,
            Category = RepairCategory.Engine,
            IssueDescription = "Olajcsere",
            Severity = 3,
            Status = RepairStatus.InProgress
        };
        RepairJobDto updated = CreateDto(12);
        _repairJobService.UpdateAsync(12, request, Arg.Any<CancellationToken>()).Returns(updated);
        RepairJobsController sut = CreateSut();

        // Act
        ActionResult<RepairJobDto> response = await sut.Update(12, request, CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(updated, ok.Value);
    }

    [Fact]
    public async Task ValidStatusRequest_UpdateStatus_DelegatesToServiceAndReturnsOk()
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = "Kész."
        };
        RepairJobDto updated = CreateDto(18) with { Status = RepairStatus.Completed, RepairLog = "Kész." };
        _repairJobService.UpdateStatusAsync(18, request, Arg.Any<CancellationToken>()).Returns(updated);
        RepairJobsController sut = CreateSut();

        // Act
        ActionResult<RepairJobDto> response = await sut.UpdateStatus(18, request, CancellationToken.None);

        // Assert
        OkObjectResult ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(updated, ok.Value);
        await _repairJobService.Received(1).UpdateStatusAsync(18, request, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExistingJob_Delete_DelegatesToServiceAndReturnsNoContent()
    {
        // Arrange
        RepairJobsController sut = CreateSut();

        // Act
        IActionResult response = await sut.Delete(24, CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(response);
        await _repairJobService.Received(1).DeleteAsync(24, Arg.Any<CancellationToken>());
    }
}
