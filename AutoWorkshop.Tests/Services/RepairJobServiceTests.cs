using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;
using AutoWorkshop.Contracts.Validation;
using AutoWorkshop.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AutoWorkshop.Tests.Services;

// Munka service egységtesztek (dinamikus munkaóra, egyirányú állapotváltás, kötelező napló)
public sealed class RepairJobServiceTests
{
    private const int ReferenceYear = 2026;

    private readonly IRepairJobRepository _repairJobRepository = Substitute.For<IRepairJobRepository>();
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly IWorkHourEstimator _workHourEstimator = Substitute.For<IWorkHourEstimator>();
    private readonly FixedTimeProvider _timeProvider = new(ReferenceYear);
    private readonly ILogger<RepairJobService> _logger = Substitute.For<ILogger<RepairJobService>>();

    private RepairJobService CreateSut() =>
        new(_repairJobRepository, _customerRepository, _workHourEstimator, _timeProvider, _logger);

    private static Customer CreateCustomer(int id = 1, string fullName = "Kovács Péter") =>
        new()
        {
            Id = id,
            FullName = fullName,
            Address = "4024 Debrecen, Piac u. 10.",
            Email = "kovacs.peter@pelda.hu"
        };

    private static RepairJob CreateJob(
        int id = 10,
        int customerId = 1,
        string customerName = "Kovács Péter",
        RepairStatus status = RepairStatus.Registered,
        string? repairLog = null) =>
        new()
        {
            Id = id,
            CustomerId = customerId,
            Customer = CreateCustomer(customerId, customerName),
            LicensePlate = "ABC-123",
            ManufactureYear = 2018,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetétek kopottak.",
            Severity = 6,
            RepairLog = repairLog,
            Status = status
        };

    [Fact]
    public void NullRepairJobRepository_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        IRepairJobRepository? repository = null;

        // Act
        Action act = () => _ = new RepairJobService(repository!, _customerRepository, _workHourEstimator, _timeProvider, _logger);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void NullCustomerRepository_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        ICustomerRepository? repository = null;

        // Act
        Action act = () => _ = new RepairJobService(_repairJobRepository, repository!, _workHourEstimator, _timeProvider, _logger);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void NullWorkHourEstimator_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        IWorkHourEstimator? estimator = null;

        // Act
        Action act = () => _ = new RepairJobService(_repairJobRepository, _customerRepository, estimator!, _timeProvider, _logger);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void NullTimeProvider_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        TimeProvider? timeProvider = null;

        // Act
        Action act = () => _ = new RepairJobService(_repairJobRepository, _customerRepository, _workHourEstimator, timeProvider!, _logger);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void NullLogger_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        ILogger<RepairJobService>? logger = null;

        // Act
        Action act = () => _ = new RepairJobService(_repairJobRepository, _customerRepository, _workHourEstimator, _timeProvider, logger!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public async Task ExistingJobs_GetAllAsync_QueriesActiveCountAndInvokesEstimatorForEachJob()
    {
        // Arrange
        RepairJob job1 = CreateJob(id: 1, customerId: 1, customerName: "Kovács Péter");
        RepairJob job2 = new()
        {
            Id = 2,
            CustomerId = 2,
            Customer = CreateCustomer(2, "Nagy Eszter"),
            LicensePlate = "XYZ-789",
            ManufactureYear = 2010,
            Category = RepairCategory.Engine,
            IssueDescription = "Motor olajfolyás.",
            Severity = 9,
            RepairLog = "Tömítés csere folyamatban.",
            Status = RepairStatus.InProgress
        };

        _repairJobRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns([job1, job2]);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(4);
        _workHourEstimator.Estimate(RepairCategory.Brakes, 2018, 6, 4).Returns(2.88m);
        _workHourEstimator.Estimate(RepairCategory.Engine, 2010, 9, 4).Returns(11.52m);

        RepairJobService sut = CreateSut();

        // Act
        IReadOnlyList<RepairJobDto> result = await sut.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(2.88m, result[0].EstimatedHours);
        Assert.Equal("Kovács Péter", result[0].CustomerName);
        Assert.Equal(11.52m, result[1].EstimatedHours);
        Assert.Equal("Nagy Eszter", result[1].CustomerName);

        await _repairJobRepository.Received(1).CountActiveAsync(Arg.Any<CancellationToken>());
        _workHourEstimator.Received(1).Estimate(RepairCategory.Brakes, 2018, 6, 4);
        _workHourEstimator.Received(1).Estimate(RepairCategory.Engine, 2010, 9, 4);
    }

    [Fact]
    public async Task NoJobs_GetAllAsync_ReturnsEmptyWithoutCountingActiveJobs()
    {
        // Arrange
        _repairJobRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<RepairJob>());
        RepairJobService sut = CreateSut();

        // Act
        IReadOnlyList<RepairJobDto> result = await sut.GetAllAsync();

        // Assert
        Assert.Empty(result);
        await _repairJobRepository.DidNotReceive().CountActiveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExistingJob_GetByIdAsync_ReturnsMappedDtoWithDynamicEstimate()
    {
        // Arrange
        RepairJob job = CreateJob(id: 15);
        _repairJobRepository.GetByIdAsync(15, true, true, Arg.Any<CancellationToken>()).Returns(job);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(2);
        _workHourEstimator.Estimate(job.Category, job.ManufactureYear, job.Severity, 2).Returns(2.88m);

        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.GetByIdAsync(15);

        // Assert
        Assert.Equal(15, result.Id);
        Assert.Equal("Kovács Péter", result.CustomerName);
        Assert.Equal(2.88m, result.EstimatedHours);
        await _repairJobRepository.Received(1).GetByIdAsync(15, true, true, Arg.Any<CancellationToken>());
        await _repairJobRepository.Received(1).CountActiveAsync(Arg.Any<CancellationToken>());
        _workHourEstimator.Received(1).Estimate(job.Category, job.ManufactureYear, job.Severity, 2);
    }

    [Fact]
    public async Task MissingJob_GetByIdAsync_ThrowsEntityNotFoundException()
    {
        // Arrange
        _repairJobRepository.GetByIdAsync(404, true, true, Arg.Any<CancellationToken>()).Returns((RepairJob?)null);
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() => sut.GetByIdAsync(404));

        // Assert
        Assert.Equal(404, ex.EntityId);
        await _repairJobRepository.DidNotReceive().CountActiveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExistingCustomerWithJobs_GetByCustomerIdAsync_ReturnsEstimatedJobs()
    {
        // Arrange
        RepairJob job = CreateJob(id: 3, customerId: 5, customerName: "Tóth Bence");
        _customerRepository.ExistsAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        _repairJobRepository.GetByCustomerIdAsync(5, Arg.Any<CancellationToken>()).Returns([job]);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(1);
        _workHourEstimator.Estimate(job.Category, job.ManufactureYear, job.Severity, 1).Returns(2.40m);

        RepairJobService sut = CreateSut();

        // Act
        IReadOnlyList<RepairJobDto> result = await sut.GetByCustomerIdAsync(5);

        // Assert
        Assert.Single(result);
        Assert.Equal(2.40m, result[0].EstimatedHours);
        Assert.Equal("Tóth Bence", result[0].CustomerName);
        await _repairJobRepository.Received(1).CountActiveAsync(Arg.Any<CancellationToken>());
        _workHourEstimator.Received(1).Estimate(job.Category, job.ManufactureYear, job.Severity, 1);
    }

    [Fact]
    public async Task ExistingCustomerWithNoJobs_GetByCustomerIdAsync_ReturnsEmptyWithoutCountingActiveJobs()
    {
        // Arrange
        _customerRepository.ExistsAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        _repairJobRepository.GetByCustomerIdAsync(5, Arg.Any<CancellationToken>()).Returns(Array.Empty<RepairJob>());
        RepairJobService sut = CreateSut();

        // Act
        IReadOnlyList<RepairJobDto> result = await sut.GetByCustomerIdAsync(5);

        // Assert
        Assert.Empty(result);
        await _repairJobRepository.DidNotReceive().CountActiveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingCustomer_GetByCustomerIdAsync_ThrowsEntityNotFoundException()
    {
        // Arrange
        _customerRepository.ExistsAsync(999, Arg.Any<CancellationToken>()).Returns(false);
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => sut.GetByCustomerIdAsync(999));

        // Assert
        Assert.Equal(999, ex.EntityId);
        await _repairJobRepository.DidNotReceive().GetByCustomerIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullRequest_CreateAsync_ThrowsArgumentNullException()
    {
        // Arrange
        RepairJobService sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CreateAsync(null!);

        // Assert
        await Assert.ThrowsAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task ValidRequest_CreateAsync_ForcesRegisteredStatusTrimsFieldsAndComputesEstimate()
    {
        // Arrange
        Customer customer = CreateCustomer(id: 3, fullName: "Szabó Anna");
        _customerRepository.GetByIdAsync(3, true, Arg.Any<CancellationToken>()).Returns(customer);
        _repairJobRepository.AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                RepairJob entity = callInfo.Arg<RepairJob>();
                entity.Id = 25;
                return entity;
            });
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(3);
        _workHourEstimator.Estimate(RepairCategory.Suspension, 2020, 7, 3).Returns(4.32m);

        CreateRepairJobRequest request = new()
        {
            CustomerId = 3,
            LicensePlate = "  DEF-456  ",
            ManufactureYear = 2020,
            Category = RepairCategory.Suspension,
            IssueDescription = "  Kopogó első lengéscsillapító.  ",
            Severity = 7,
            RepairLog = "   "
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.CreateAsync(request);

        // Assert
        Assert.Equal(25, result.Id);
        Assert.Equal("Szabó Anna", result.CustomerName);
        Assert.Equal("DEF-456", result.LicensePlate);
        Assert.Equal("Kopogó első lengéscsillapító.", result.IssueDescription);
        Assert.Null(result.RepairLog);
        Assert.Equal(RepairStatus.Registered, result.Status);
        Assert.Equal(4.32m, result.EstimatedHours);

        await _repairJobRepository.Received(1).AddAsync(
            Arg.Is<RepairJob>(j =>
                j.CustomerId == 3 &&
                j.LicensePlate == "DEF-456" &&
                j.IssueDescription == "Kopogó első lengéscsillapító." &&
                j.RepairLog == null &&
                j.Status == RepairStatus.Registered),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingCustomer_CreateAsync_ThrowsEntityNotFoundExceptionAndSkipsAdd()
    {
        // Arrange
        _customerRepository.GetByIdAsync(88, true, Arg.Any<CancellationToken>()).Returns((Customer?)null);
        CreateRepairJobRequest request = new()
        {
            CustomerId = 88,
            LicensePlate = "ABC-123",
            ManufactureYear = 2021,
            Category = RepairCategory.Bodywork,
            IssueDescription = "Horpadt sárvédő.",
            Severity = 3
        };
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() => sut.CreateAsync(request));

        // Assert
        Assert.Equal(88, ex.EntityId);
        await _repairJobRepository.DidNotReceive().AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvalidAndWhitespaceFields_CreateAsync_ThrowsDomainValidationExceptionAndSkipsRepositories()
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 0,
            LicensePlate = "   ",
            ManufactureYear = 1850,
            Category = (RepairCategory)99,
            IssueDescription = " \t ",
            Severity = 11
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(RepairJob.CustomerId), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.LicensePlate), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.ManufactureYear), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.Category), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.IssueDescription), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.Severity), ex.Errors.Keys);
        await _customerRepository.DidNotReceive().GetByIdAsync(Arg.Any<int>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _repairJobRepository.DidNotReceive().AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("abc-123")]
    [InlineData("AABB-123")]
    [InlineData("AA\tBB-123")]
    [InlineData("AA\nBB-123")]
    public async Task NonWhitespaceInvalidLicensePlate_CreateAsync_ThrowsDomainValidationException(string invalidPlate)
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = invalidPlate,
            ManufactureYear = 2021,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fékpofa csere.",
            Severity = 5
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.True(ex.Errors.TryGetValue(nameof(RepairJob.LicensePlate), out string[]? messages));
        Assert.Contains(LicensePlateRules.ValidationErrorMessage, messages);
        await _repairJobRepository.DidNotReceive().AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FutureManufactureYear_CreateAsync_ThrowsDomainValidationException()
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = ReferenceYear + 1,
            Category = RepairCategory.Engine,
            IssueDescription = "Motor zaj.",
            Severity = 5
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(RepairJob.ManufactureYear), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task SeverityBelowMinimum_CreateAsync_ThrowsDomainValidationException(int invalidSeverity)
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2021,
            Category = RepairCategory.Bodywork,
            IssueDescription = "Karcolás az ajtón.",
            Severity = invalidSeverity
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(RepairJob.Severity), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExceedingMaxFieldLengths_CreateAsync_ThrowsDomainValidationException()
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = new string('A', 21),
            ManufactureYear = 2021,
            Category = RepairCategory.Suspension,
            IssueDescription = new string('B', 1001),
            Severity = 5,
            RepairLog = new string('C', 2001)
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(RepairJob.LicensePlate), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.IssueDescription), ex.Errors.Keys);
        Assert.Contains(nameof(RepairJob.RepairLog), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullRequest_UpdateAsync_ThrowsArgumentNullException()
    {
        // Arrange
        RepairJobService sut = CreateSut();

        // Act
        Func<Task> act = () => sut.UpdateAsync(10, null!);

        // Assert
        await Assert.ThrowsAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task UndefinedStatus_UpdateAsync_ThrowsDomainValidationException()
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2020,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fék ellenőrzés.",
            Severity = 4,
            Status = (RepairStatus)99
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.UpdateAsync(10, request));

        // Assert
        Assert.Contains(nameof(RepairJob.Status), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingJob_UpdateAsync_ThrowsEntityNotFoundException()
    {
        // Arrange
        _repairJobRepository.GetByIdAsync(77, false, true, Arg.Any<CancellationToken>()).Returns((RepairJob?)null);
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2020,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fék ellenőrzés.",
            Severity = 4,
            Status = RepairStatus.InProgress
        };
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => sut.UpdateAsync(77, request));

        // Assert
        Assert.Equal(77, ex.EntityId);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(RepairStatus.Registered, RepairStatus.Registered, null, null)]
    [InlineData(RepairStatus.Registered, RepairStatus.InProgress, "   ", null)]
    [InlineData(RepairStatus.Registered, RepairStatus.Completed, "  Gyors javítás elvégezve.  ", "Gyors javítás elvégezve.")]
    [InlineData(RepairStatus.InProgress, RepairStatus.InProgress, "Részleges javítás.", "Részleges javítás.")]
    [InlineData(RepairStatus.InProgress, RepairStatus.Completed, "Fékbetét csere kész, próbaút sikeres.", "Fékbetét csere kész, próbaút sikeres.")]
    [InlineData(RepairStatus.Completed, RepairStatus.Completed, "Javítási napló kiegészítve.", "Javítási napló kiegészítve.")]
    public async Task ValidForwardOrSameTransitions_UpdateAsync_UpdatesJobAndRecalculatesEstimate(
        RepairStatus currentStatus,
        RepairStatus targetStatus,
        string? repairLog,
        string? expectedRepairLog)
    {
        // Arrange
        RepairJob existing = CreateJob(id: 10, status: currentStatus, repairLog: "Korábbi bejegyzés");
        _repairJobRepository.GetByIdAsync(10, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(5);
        _workHourEstimator.Estimate(RepairCategory.Brakes, 2019, 8, 5).Returns(4.48m);

        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "GHI-321",
            ManufactureYear = 2019,
            Category = RepairCategory.Brakes,
            IssueDescription = "Féktárcsa csere.",
            Severity = 8,
            RepairLog = repairLog,
            Status = targetStatus
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateAsync(10, request);

        // Assert
        Assert.Equal(targetStatus, result.Status);
        Assert.Equal("GHI-321", result.LicensePlate);
        Assert.Equal(expectedRepairLog, result.RepairLog);
        Assert.Equal(4.48m, result.EstimatedHours);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
        await _repairJobRepository.Received(1).CountActiveAsync(Arg.Any<CancellationToken>());
        _workHourEstimator.Received(1).Estimate(RepairCategory.Brakes, 2019, 8, 5);
    }

    [Theory]
    [InlineData(RepairStatus.InProgress, RepairStatus.Registered)]
    [InlineData(RepairStatus.Completed, RepairStatus.InProgress)]
    [InlineData(RepairStatus.Completed, RepairStatus.Registered)]
    public async Task ForbiddenBackwardTransitions_UpdateAsync_ThrowsInvalidStatusTransitionException(
        RepairStatus currentStatus,
        RepairStatus attemptedStatus)
    {
        // Arrange
        RepairJob existing = CreateJob(id: 12, status: currentStatus, repairLog: "Elvégzett munka.");
        _repairJobRepository.GetByIdAsync(12, false, true, Arg.Any<CancellationToken>()).Returns(existing);

        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2018,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetétek kopottak.",
            Severity = 6,
            RepairLog = "Napló",
            Status = attemptedStatus
        };
        RepairJobService sut = CreateSut();

        // Act
        InvalidStatusTransitionException ex = await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => sut.UpdateAsync(12, request));

        // Assert
        Assert.Equal(currentStatus, ex.CurrentStatus);
        Assert.Equal(attemptedStatus, ex.AttemptedStatus);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CompletedStatusWithMissingOrWhitespaceLog_UpdateAsync_ThrowsDomainValidationException(
        string? invalidLog)
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2018,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetétek kopottak.",
            Severity = 6,
            RepairLog = invalidLog,
            Status = RepairStatus.Completed
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.UpdateAsync(10, request));

        // Assert
        Assert.Contains(nameof(RepairJob.RepairLog), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReassigningToExistingCustomer_UpdateAsync_UpdatesCustomerReference()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 14, customerId: 1, customerName: "Régi Ügyfél");
        Customer newCustomer = CreateCustomer(id: 2, fullName: "Új Ügyfél");
        _repairJobRepository.GetByIdAsync(14, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _customerRepository.GetByIdAsync(2, false, Arg.Any<CancellationToken>()).Returns(newCustomer);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(1);
        _workHourEstimator.Estimate(RepairCategory.Brakes, 2018, 5, 1).Returns(3.0m);

        UpdateRepairJobRequest request = new()
        {
            CustomerId = 2,
            LicensePlate = "ABC-123",
            ManufactureYear = 2018,
            Category = RepairCategory.Brakes,
            IssueDescription = "Átvett gépjármű.",
            Severity = 5,
            Status = RepairStatus.Registered
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateAsync(14, request);

        // Assert
        Assert.Equal(2, result.CustomerId);
        Assert.Equal("Új Ügyfél", result.CustomerName);
        Assert.Equal(3.0m, result.EstimatedHours);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
        _workHourEstimator.Received(1).Estimate(RepairCategory.Brakes, 2018, 5, 1);
    }

    [Fact]
    public async Task ReassigningToMissingCustomer_UpdateAsync_ThrowsEntityNotFoundExceptionAndSkipsUpdate()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 14, customerId: 1, customerName: "Régi Ügyfél");
        _repairJobRepository.GetByIdAsync(14, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _customerRepository.GetByIdAsync(999, false, Arg.Any<CancellationToken>()).Returns((Customer?)null);

        UpdateRepairJobRequest request = new()
        {
            CustomerId = 999,
            LicensePlate = "ABC-123",
            ManufactureYear = 2018,
            Category = RepairCategory.Brakes,
            IssueDescription = "Átvett gépjármű.",
            Severity = 5,
            Status = RepairStatus.Registered
        };
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => sut.UpdateAsync(14, request));

        // Assert
        Assert.Equal(999, ex.EntityId);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullRequest_UpdateStatusAsync_ThrowsArgumentNullException()
    {
        // Arrange
        RepairJobService sut = CreateSut();

        // Act
        Func<Task> act = () => sut.UpdateStatusAsync(20, null!);

        // Assert
        await Assert.ThrowsAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task UndefinedStatus_UpdateStatusAsync_ThrowsDomainValidationException()
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = (RepairStatus)99
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.UpdateStatusAsync(20, request));

        // Assert
        Assert.Contains(nameof(RepairJob.Status), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExceedingMaxRepairLogLength_UpdateStatusAsync_ThrowsDomainValidationException()
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = new string('X', 2001)
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.UpdateStatusAsync(20, request));

        // Assert
        Assert.Contains(nameof(RepairJob.RepairLog), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingJob_UpdateStatusAsync_ThrowsEntityNotFoundException()
    {
        // Arrange
        _repairJobRepository.GetByIdAsync(555, false, true, Arg.Any<CancellationToken>()).Returns((RepairJob?)null);
        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.InProgress
        };
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => sut.UpdateStatusAsync(555, request));

        // Assert
        Assert.Equal(555, ex.EntityId);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisteredToInProgressWithNullLog_UpdateStatusAsync_PreservesExistingRepairLog()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 22, status: RepairStatus.Registered, repairLog: "Előzetes diagnosztika.");
        _repairJobRepository.GetByIdAsync(22, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(2);
        _workHourEstimator.Estimate(existing.Category, existing.ManufactureYear, existing.Severity, 2).Returns(2.88m);

        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.InProgress,
            RepairLog = null
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateStatusAsync(22, request);

        // Assert
        Assert.Equal(RepairStatus.InProgress, result.Status);
        Assert.Equal("Előzetes diagnosztika.", result.RepairLog);
        Assert.Equal("Előzetes diagnosztika.", existing.RepairLog);
        Assert.Equal(2.88m, result.EstimatedHours);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisteredToInProgressWithWhitespaceLog_UpdateStatusAsync_ClearsExistingRepairLog()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 23, status: RepairStatus.Registered, repairLog: "Régi megjegyzés.");
        _repairJobRepository.GetByIdAsync(23, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(1);
        _workHourEstimator.Estimate(existing.Category, existing.ManufactureYear, existing.Severity, 1).Returns(2.40m);

        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.InProgress,
            RepairLog = "   "
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateStatusAsync(23, request);

        // Assert
        Assert.Equal(RepairStatus.InProgress, result.Status);
        Assert.Null(result.RepairLog);
        Assert.Null(existing.RepairLog);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisteredToCompletedWithValidLog_UpdateStatusAsync_CompletesAndTrimsLog()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 24, status: RepairStatus.Registered);
        _repairJobRepository.GetByIdAsync(24, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(0);
        _workHourEstimator.Estimate(existing.Category, existing.ManufactureYear, existing.Severity, 0).Returns(2.40m);

        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = "  Gyorsan elvégezve.  "
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateStatusAsync(24, request);

        // Assert
        Assert.Equal(RepairStatus.Completed, result.Status);
        Assert.Equal("Gyorsan elvégezve.", result.RepairLog);
        Assert.Equal(2.40m, result.EstimatedHours);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ValidForwardTransitionToCompletedWithLog_UpdateStatusAsync_TrimsLogAndSaves()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 20, status: RepairStatus.InProgress);
        _repairJobRepository.GetByIdAsync(20, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(0);
        _workHourEstimator.Estimate(existing.Category, existing.ManufactureYear, existing.Severity, 0).Returns(2.40m);

        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = "  Minden hiba kijavítva, átadásra kész.  "
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateStatusAsync(20, request);

        // Assert
        Assert.Equal(RepairStatus.Completed, result.Status);
        Assert.Equal("Minden hiba kijavítva, átadásra kész.", result.RepairLog);
        Assert.Equal(2.40m, result.EstimatedHours);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(RepairStatus.InProgress, RepairStatus.Registered)]
    [InlineData(RepairStatus.Completed, RepairStatus.InProgress)]
    [InlineData(RepairStatus.Completed, RepairStatus.Registered)]
    public async Task ForbiddenBackwardTransition_UpdateStatusAsync_ThrowsInvalidStatusTransitionException(
        RepairStatus currentStatus,
        RepairStatus attemptedStatus)
    {
        // Arrange
        RepairJob existing = CreateJob(id: 21, status: currentStatus, repairLog: "Befejezve.");
        _repairJobRepository.GetByIdAsync(21, false, true, Arg.Any<CancellationToken>()).Returns(existing);

        UpdateRepairJobStatusRequest request = new()
        {
            Status = attemptedStatus
        };
        RepairJobService sut = CreateSut();

        // Act
        InvalidStatusTransitionException ex = await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => sut.UpdateStatusAsync(21, request));

        // Assert
        Assert.Equal(currentStatus, ex.CurrentStatus);
        Assert.Equal(attemptedStatus, ex.AttemptedStatus);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CompletedWithoutOrWhitespaceLog_UpdateStatusAsync_ThrowsDomainValidationException(
        string? invalidLog)
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = invalidLog
        };
        RepairJobService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.UpdateStatusAsync(20, request));

        // Assert
        Assert.Contains(nameof(RepairJob.RepairLog), ex.Errors.Keys);
        await _repairJobRepository.DidNotReceive().UpdateAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExistingJob_DeleteAsync_RemovesJobFromRepository()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 30);
        _repairJobRepository.GetByIdAsync(30, false, false, Arg.Any<CancellationToken>()).Returns(existing);
        RepairJobService sut = CreateSut();

        // Act
        await sut.DeleteAsync(30);

        // Assert
        await _repairJobRepository.Received(1).GetByIdAsync(30, false, false, Arg.Any<CancellationToken>());
        await _repairJobRepository.Received(1).DeleteAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingJob_DeleteAsync_ThrowsEntityNotFoundExceptionAndSkipsDelete()
    {
        // Arrange
        _repairJobRepository.GetByIdAsync(999, false, false, Arg.Any<CancellationToken>()).Returns((RepairJob?)null);
        RepairJobService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() => sut.DeleteAsync(999));

        // Assert
        Assert.Equal(999, ex.EntityId);
        await _repairJobRepository.DidNotReceive().DeleteAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ModernHungarianLicensePlate_CreateAsync_NormalizesWhitespaceAndPersistsJob()
    {
        // Arrange
        Customer customer = CreateCustomer(id: 4, fullName: "Varga Zoltán");
        _customerRepository.GetByIdAsync(4, true, Arg.Any<CancellationToken>()).Returns(customer);
        _repairJobRepository.AddAsync(Arg.Any<RepairJob>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                RepairJob entity = callInfo.Arg<RepairJob>();
                entity.Id = 55;
                return entity;
            });
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(1);
        _workHourEstimator.Estimate(RepairCategory.Engine, 2023, 5, 1).Returns(2.40m);

        CreateRepairJobRequest request = new()
        {
            CustomerId = 4,
            LicensePlate = "  AA   BB-456  ",
            ManufactureYear = 2023,
            Category = RepairCategory.Engine,
            IssueDescription = "Időszakos vezérlés ellenőrzés.",
            Severity = 5
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.CreateAsync(request);

        // Assert
        Assert.Equal("AA BB-456", result.LicensePlate);
        await _repairJobRepository.Received(1).AddAsync(
            Arg.Is<RepairJob>(j => j.LicensePlate == "AA BB-456"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ModernHungarianLicensePlate_UpdateAsync_NormalizesAndPersistsNewPlateFormat()
    {
        // Arrange
        RepairJob existing = CreateJob(id: 60, status: RepairStatus.Registered);
        _repairJobRepository.GetByIdAsync(60, false, true, Arg.Any<CancellationToken>()).Returns(existing);
        _repairJobRepository.CountActiveAsync(Arg.Any<CancellationToken>()).Returns(2);
        _workHourEstimator.Estimate(RepairCategory.Brakes, 2024, 4, 2).Returns(0.96m);

        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "  AE  CD-789 ",
            ManufactureYear = 2024,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fékfolyadék csere.",
            Severity = 4,
            Status = RepairStatus.InProgress
        };
        RepairJobService sut = CreateSut();

        // Act
        RepairJobDto result = await sut.UpdateAsync(60, request);

        // Assert
        Assert.Equal("AE CD-789", result.LicensePlate);
        Assert.Equal("AE CD-789", existing.LicensePlate);
        await _repairJobRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }
}
