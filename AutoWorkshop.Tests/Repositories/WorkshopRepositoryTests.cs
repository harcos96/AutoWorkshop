using AutoWorkshop.Api.Data;
using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Contracts.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Tests.Repositories;

// Valódi in-memory SQLite tesztek: kaszkádolt törlés, CountActiveAsync, AsNoTracking és detached Update
public sealed class WorkshopRepositoryTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private DbContextOptions<WorkshopDbContext> _dbOptions = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _dbOptions = new DbContextOptionsBuilder<WorkshopDbContext>()
            .UseSqlite(_connection)
            .Options;

        await using WorkshopDbContext context = new(_dbOptions);
        await context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
    }

    private WorkshopDbContext CreateDbContext() => new(_dbOptions);

    private static Customer CreateCustomer(string fullName = "Kovács Péter", string email = "kovacs@pelda.hu") =>
        new()
        {
            FullName = fullName,
            Address = "4024 Debrecen, Piac u. 10.",
            Email = email
        };

    private static RepairJob CreateJob(
        int customerId,
        string licensePlate = "ABC-123",
        RepairStatus status = RepairStatus.Registered,
        string? repairLog = null) =>
        new()
        {
            CustomerId = customerId,
            LicensePlate = licensePlate,
            ManufactureYear = 2020,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetét csere.",
            Severity = 6,
            RepairLog = repairLog,
            Status = status
        };

    [Fact]
    public async Task CustomerWithRepairJobs_DeleteAsync_CascadesDeletionToRepairJobsInSqlite()
    {
        // Arrange
        int customerId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            CustomerRepository customerRepo = new(seedContext);
            RepairJobRepository jobRepo = new(seedContext);

            Customer customer = await customerRepo.AddAsync(CreateCustomer());
            customerId = customer.Id;
            await jobRepo.AddAsync(CreateJob(customerId, "ABC-123", RepairStatus.Registered));
            await jobRepo.AddAsync(CreateJob(customerId, "DEF-456", RepairStatus.InProgress));
        }

        // Act
        await using (WorkshopDbContext deleteContext = CreateDbContext())
        {
            CustomerRepository customerRepo = new(deleteContext);
            Customer? existing = await customerRepo.GetByIdAsync(customerId, asNoTracking: false);
            Assert.NotNull(existing);
            await customerRepo.DeleteAsync(existing);
        }

        // Assert
        await using WorkshopDbContext verifyContext = CreateDbContext();
        Assert.False(await verifyContext.Customers.AnyAsync(c => c.Id == customerId));
        Assert.Empty(await verifyContext.RepairJobs.ToListAsync());
    }

    [Fact]
    public async Task MixedStatusJobs_CountActiveAsync_CountsOnlyRegisteredAndInProgressExcludingCompleted()
    {
        // Arrange
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            CustomerRepository customerRepo = new(seedContext);
            RepairJobRepository jobRepo = new(seedContext);

            Customer customer = await customerRepo.AddAsync(CreateCustomer());
            await jobRepo.AddAsync(CreateJob(customer.Id, "AAA-111", RepairStatus.Registered));
            await jobRepo.AddAsync(CreateJob(customer.Id, "BBB-222", RepairStatus.InProgress));
            await jobRepo.AddAsync(CreateJob(customer.Id, "CCC-333", RepairStatus.InProgress));
            await jobRepo.AddAsync(CreateJob(customer.Id, "DDD-444", RepairStatus.Completed, "Kész."));
            await jobRepo.AddAsync(CreateJob(customer.Id, "EEE-555", RepairStatus.Completed, "Átadva."));
        }

        await using WorkshopDbContext queryContext = CreateDbContext();
        RepairJobRepository sut = new(queryContext);

        // Act
        int activeCount = await sut.CountActiveAsync();

        // Assert
        Assert.Equal(3, activeCount);
        Assert.Empty(queryContext.ChangeTracker.Entries());
    }

    [Fact]
    public async Task ExistingJobs_GetAllAndGetByCustomerIdAsync_IncludeCustomerAndUseNoTracking()
    {
        // Arrange
        int customerId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            CustomerRepository customerRepo = new(seedContext);
            RepairJobRepository jobRepo = new(seedContext);

            Customer customer = await customerRepo.AddAsync(CreateCustomer("Szabó Anna", "szabo@pelda.hu"));
            customerId = customer.Id;
            await jobRepo.AddAsync(CreateJob(customerId, "AA BB-123"));
        }

        await using WorkshopDbContext queryContext = CreateDbContext();
        RepairJobRepository sut = new(queryContext);

        // Act
        IReadOnlyList<RepairJob> allJobs = await sut.GetAllAsync();
        IReadOnlyList<RepairJob> customerJobs = await sut.GetByCustomerIdAsync(customerId);

        // Assert
        Assert.Single(allJobs);
        Assert.NotNull(allJobs[0].Customer);
        Assert.Equal("Szabó Anna", allJobs[0].Customer!.FullName);
        Assert.Single(customerJobs);
        Assert.NotNull(customerJobs[0].Customer);
        Assert.Equal("Szabó Anna", customerJobs[0].Customer!.FullName);
        Assert.Empty(queryContext.ChangeTracker.Entries());
    }

    [Fact]
    public async Task ExistingJob_GetByIdAsyncAsNoTracking_IncludesCustomerWithoutTracking()
    {
        // Arrange
        int jobId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            Customer customer = await new CustomerRepository(seedContext).AddAsync(CreateCustomer("Tóth Bence"));
            RepairJob job = await new RepairJobRepository(seedContext).AddAsync(CreateJob(customer.Id, "KLM-987"));
            jobId = job.Id;
        }

        await using WorkshopDbContext queryContext = CreateDbContext();
        RepairJobRepository sut = new(queryContext);

        // Act
        RepairJob? result = await sut.GetByIdAsync(jobId, asNoTracking: true, includeCustomer: true);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Customer);
        Assert.Equal("Tóth Bence", result.Customer!.FullName);
        Assert.Equal(EntityState.Detached, queryContext.Entry(result).State);
    }

    [Fact]
    public async Task ExistingJob_GetByIdAsyncWithoutCustomer_TracksJobWithoutLoadingCustomerNavigation()
    {
        // Arrange
        int jobId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            Customer customer = await new CustomerRepository(seedContext).AddAsync(CreateCustomer("Varga Zoltán"));
            RepairJob job = await new RepairJobRepository(seedContext).AddAsync(CreateJob(customer.Id, "XYZ-789"));
            jobId = job.Id;
        }

        await using WorkshopDbContext queryContext = CreateDbContext();
        RepairJobRepository sut = new(queryContext);

        // Act
        RepairJob? result = await sut.GetByIdAsync(jobId, asNoTracking: false, includeCustomer: false);

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.Customer);
        Assert.Equal(EntityState.Unchanged, queryContext.Entry(result).State);
    }

    [Fact]
    public async Task ExistingCustomer_GetByIdAsyncWithTrackingFlag_RespectsAsNoTrackingOption()
    {
        // Arrange
        int customerId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            Customer customer = await new CustomerRepository(seedContext).AddAsync(CreateCustomer("Farkas Dóra"));
            customerId = customer.Id;
        }

        await using WorkshopDbContext noTrackContext = CreateDbContext();
        CustomerRepository noTrackRepo = new(noTrackContext);

        await using WorkshopDbContext trackContext = CreateDbContext();
        CustomerRepository trackRepo = new(trackContext);

        // Act
        Customer? untracked = await noTrackRepo.GetByIdAsync(customerId, asNoTracking: true);
        Customer? tracked = await trackRepo.GetByIdAsync(customerId, asNoTracking: false);

        // Assert
        Assert.NotNull(untracked);
        Assert.Equal(EntityState.Detached, noTrackContext.Entry(untracked).State);
        Assert.NotNull(tracked);
        Assert.Equal(EntityState.Unchanged, trackContext.Entry(tracked).State);
    }

    [Fact]
    public async Task DetachedEntities_UpdateAsync_AttachesAndPersistsChangesInSqlite()
    {
        // Arrange
        int customerId;
        int jobId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            Customer customer = await new CustomerRepository(seedContext).AddAsync(CreateCustomer("Régi Név"));
            customerId = customer.Id;
            RepairJob job = await new RepairJobRepository(seedContext).AddAsync(CreateJob(customerId, "OLD-111"));
            jobId = job.Id;
        }

        Customer detachedCustomer = new()
        {
            Id = customerId,
            FullName = "Új Név",
            Address = "1051 Budapest, Sas u. 4.",
            Email = "uj.nev@pelda.hu"
        };

        RepairJob detachedJob = new()
        {
            Id = jobId,
            CustomerId = customerId,
            LicensePlate = "AA BB-999",
            ManufactureYear = 2022,
            Category = RepairCategory.Engine,
            IssueDescription = "Vezérlés csere.",
            Severity = 8,
            RepairLog = "Kész.",
            Status = RepairStatus.Completed
        };

        // Act
        await using (WorkshopDbContext updateContext = CreateDbContext())
        {
            await new CustomerRepository(updateContext).UpdateAsync(detachedCustomer);
            await new RepairJobRepository(updateContext).UpdateAsync(detachedJob);
        }

        // Assert
        await using WorkshopDbContext verifyContext = CreateDbContext();
        Customer? savedCustomer = await new CustomerRepository(verifyContext).GetByIdAsync(customerId, asNoTracking: true);
        RepairJob? savedJob = await new RepairJobRepository(verifyContext).GetByIdAsync(jobId, asNoTracking: true);

        Assert.NotNull(savedCustomer);
        Assert.Equal("Új Név", savedCustomer.FullName);
        Assert.NotNull(savedJob);
        Assert.Equal("AA BB-999", savedJob.LicensePlate);
        Assert.Equal(RepairStatus.Completed, savedJob.Status);
        Assert.Equal("Kész.", savedJob.RepairLog);
    }

    [Fact]
    public async Task ExistingAndMissingIds_ExistsAsync_ReturnsExpectedBooleanWithoutTracking()
    {
        // Arrange
        int customerId;
        await using (WorkshopDbContext seedContext = CreateDbContext())
        {
            Customer customer = await new CustomerRepository(seedContext).AddAsync(CreateCustomer());
            customerId = customer.Id;
        }

        await using WorkshopDbContext queryContext = CreateDbContext();
        CustomerRepository sut = new(queryContext);

        // Act
        bool existingResult = await sut.ExistsAsync(customerId);
        bool missingResult = await sut.ExistsAsync(99999);

        // Assert
        Assert.True(existingResult);
        Assert.False(missingResult);
        Assert.Empty(queryContext.ChangeTracker.Entries());
    }
}
