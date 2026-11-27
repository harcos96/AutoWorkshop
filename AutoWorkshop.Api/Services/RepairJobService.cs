using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Api.Mapping;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;
using AutoWorkshop.Contracts.Validation;

namespace AutoWorkshop.Api.Services;

/// <summary>
/// Domain service managing repair jobs, customer association, forward-only workflow transitions,
/// mandatory completion logs, and dynamic workload-aware work-hour estimation.
/// </summary>
public sealed class RepairJobService : IRepairJobService
{
    private const int MaxLicensePlateLength = 20;
    private const int MaxIssueDescriptionLength = 1000;
    private const int MaxRepairLogLength = 2000;

    private readonly IRepairJobRepository _repairJobRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IWorkHourEstimator _workHourEstimator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RepairJobService> _logger;

    public RepairJobService(
        IRepairJobRepository repairJobRepository,
        ICustomerRepository customerRepository,
        IWorkHourEstimator workHourEstimator,
        TimeProvider timeProvider,
        ILogger<RepairJobService> logger)
    {
        ArgumentNullException.ThrowIfNull(repairJobRepository);
        ArgumentNullException.ThrowIfNull(customerRepository);
        ArgumentNullException.ThrowIfNull(workHourEstimator);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _repairJobRepository = repairJobRepository;
        _customerRepository = customerRepository;
        _workHourEstimator = workHourEstimator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RepairJobDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RepairJob> jobs = await _repairJobRepository.GetAllAsync(cancellationToken);
        if (jobs.Count == 0)
        {
            return [];
        }

        int activeJobCount = await _repairJobRepository.CountActiveAsync(cancellationToken);
        return jobs.Select(job => MapWithEstimate(job, activeJobCount)).ToArray();
    }

    public async Task<RepairJobDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        RepairJob job = await _repairJobRepository.GetByIdAsync(
                id,
                asNoTracking: true,
                includeCustomer: true,
                cancellationToken)
            ?? throw new EntityNotFoundException("munka", id);

        int activeJobCount = await _repairJobRepository.CountActiveAsync(cancellationToken);
        return MapWithEstimate(job, activeJobCount);
    }

    public async Task<IReadOnlyList<RepairJobDto>> GetByCustomerIdAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        bool customerExists = await _customerRepository.ExistsAsync(customerId, cancellationToken);
        if (!customerExists)
        {
            throw new EntityNotFoundException("ügyfél", customerId);
        }

        IReadOnlyList<RepairJob> jobs = await _repairJobRepository.GetByCustomerIdAsync(customerId, cancellationToken);
        if (jobs.Count == 0)
        {
            return [];
        }

        int activeJobCount = await _repairJobRepository.CountActiveAsync(cancellationToken);
        return jobs.Select(job => MapWithEstimate(job, activeJobCount)).ToArray();
    }

    public async Task<RepairJobDto> CreateAsync(
        CreateRepairJobRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatedJobFields fields = ValidateJobFields(
            request.CustomerId,
            request.LicensePlate,
            request.ManufactureYear,
            request.Category,
            request.IssueDescription,
            request.Severity,
            request.RepairLog,
            RepairStatus.Registered);

        Customer customer = await _customerRepository.GetByIdAsync(
                fields.CustomerId,
                asNoTracking: true,
                cancellationToken)
            ?? throw new EntityNotFoundException("ügyfél", fields.CustomerId);

        RepairJob job = new()
        {
            CustomerId = customer.Id,
            LicensePlate = fields.LicensePlate,
            ManufactureYear = fields.ManufactureYear,
            Category = fields.Category,
            IssueDescription = fields.IssueDescription,
            Severity = fields.Severity,
            RepairLog = fields.RepairLog,
            Status = RepairStatus.Registered
        };

        RepairJob created = await _repairJobRepository.AddAsync(job, cancellationToken);
        int activeJobCount = await _repairJobRepository.CountActiveAsync(cancellationToken);

        _logger.LogInformation(
            "Created repair job {RepairJobId} for customer {CustomerId} with category {Category}.",
            created.Id,
            created.CustomerId,
            created.Category);

        return MapWithEstimate(created, activeJobCount, customer.FullName);
    }

    public async Task<RepairJobDto> UpdateAsync(
        int id,
        UpdateRepairJobRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatedJobFields fields = ValidateJobFields(
            request.CustomerId,
            request.LicensePlate,
            request.ManufactureYear,
            request.Category,
            request.IssueDescription,
            request.Severity,
            request.RepairLog,
            request.Status);

        RepairJob existing = await _repairJobRepository.GetByIdAsync(
                id,
                asNoTracking: false,
                includeCustomer: true,
                cancellationToken)
            ?? throw new EntityNotFoundException("munka", id);

        if (!existing.Status.CanTransitionTo(fields.Status))
        {
            throw new InvalidStatusTransitionException(existing.Status, fields.Status);
        }

        RepairStatus previousStatus = existing.Status;
        string? customerName = existing.Customer?.FullName;
        if (existing.CustomerId != fields.CustomerId || existing.Customer is null)
        {
            Customer targetCustomer = await _customerRepository.GetByIdAsync(
                    fields.CustomerId,
                    asNoTracking: false,
                    cancellationToken)
                ?? throw new EntityNotFoundException("ügyfél", fields.CustomerId);

            existing.CustomerId = targetCustomer.Id;
            existing.Customer = targetCustomer;
            customerName = targetCustomer.FullName;
        }

        existing.LicensePlate = fields.LicensePlate;
        existing.ManufactureYear = fields.ManufactureYear;
        existing.Category = fields.Category;
        existing.IssueDescription = fields.IssueDescription;
        existing.Severity = fields.Severity;
        existing.RepairLog = fields.RepairLog;
        existing.Status = fields.Status;

        await _repairJobRepository.UpdateAsync(existing, cancellationToken);
        int activeJobCount = await _repairJobRepository.CountActiveAsync(cancellationToken);

        _logger.LogInformation(
            "Updated repair job {RepairJobId} (status {PreviousStatus} -> {NewStatus}).",
            existing.Id,
            previousStatus,
            existing.Status);

        return MapWithEstimate(existing, activeJobCount, customerName);
    }

    public async Task<RepairJobDto> UpdateStatusAsync(
        int id,
        UpdateRepairJobStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Dictionary<string, List<string>> errors = new(StringComparer.Ordinal);

        if (!Enum.IsDefined(request.Status))
        {
            AddError(errors, nameof(RepairJob.Status), "Érvényes munka állapot megadása kötelező.");
        }

        string? normalizedLog = NormalizeOptionalText(request.RepairLog);
        if (normalizedLog is not null && normalizedLog.Length > MaxRepairLogLength)
        {
            AddError(errors, nameof(RepairJob.RepairLog), $"A javítási napló legfeljebb {MaxRepairLogLength} karakter lehet.");
        }

        if (request.Status == RepairStatus.Completed && string.IsNullOrWhiteSpace(request.RepairLog))
        {
            AddError(errors, nameof(RepairJob.RepairLog), "Befejezett állapothoz a javítási napló kitöltése kötelező.");
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal));
        }

        RepairJob existing = await _repairJobRepository.GetByIdAsync(
                id,
                asNoTracking: false,
                includeCustomer: true,
                cancellationToken)
            ?? throw new EntityNotFoundException("munka", id);

        if (!existing.Status.CanTransitionTo(request.Status))
        {
            throw new InvalidStatusTransitionException(existing.Status, request.Status);
        }

        RepairStatus previousStatus = existing.Status;
        existing.Status = request.Status;
        if (request.RepairLog is not null || request.Status == RepairStatus.Completed)
        {
            existing.RepairLog = normalizedLog;
        }

        await _repairJobRepository.UpdateAsync(existing, cancellationToken);
        int activeJobCount = await _repairJobRepository.CountActiveAsync(cancellationToken);

        _logger.LogInformation(
            "Updated status of repair job {RepairJobId} ({PreviousStatus} -> {NewStatus}).",
            existing.Id,
            previousStatus,
            existing.Status);

        return MapWithEstimate(existing, activeJobCount);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        RepairJob existing = await _repairJobRepository.GetByIdAsync(
                id,
                asNoTracking: false,
                includeCustomer: false,
                cancellationToken)
            ?? throw new EntityNotFoundException("munka", id);

        await _repairJobRepository.DeleteAsync(existing, cancellationToken);
        _logger.LogInformation("Deleted repair job {RepairJobId}.", existing.Id);
    }

    private RepairJobDto MapWithEstimate(
        RepairJob job,
        int activeJobCount,
        string? fallbackCustomerName = null)
    {
        decimal estimatedHours = _workHourEstimator.Estimate(
            job.Category,
            job.ManufactureYear,
            job.Severity,
            activeJobCount);

        return job.ToDto(estimatedHours, fallbackCustomerName);
    }

    private ValidatedJobFields ValidateJobFields(
        int customerId,
        string? licensePlate,
        int manufactureYear,
        RepairCategory category,
        string? issueDescription,
        int severity,
        string? repairLog,
        RepairStatus status)
    {
        Dictionary<string, List<string>> errors = new(StringComparer.Ordinal);
        int currentYear = _timeProvider.GetUtcNow().Year;

        if (customerId < 1)
        {
            AddError(errors, nameof(RepairJob.CustomerId), "Érvényes ügyfél kiválasztása kötelező.");
        }

        string normalizedPlate = licensePlate is null ? string.Empty : LicensePlateRules.Normalize(licensePlate);
        if (string.IsNullOrWhiteSpace(normalizedPlate))
        {
            AddError(errors, nameof(RepairJob.LicensePlate), "A rendszám megadása kötelező.");
        }
        else
        {
            if (normalizedPlate.Length > MaxLicensePlateLength)
            {
                AddError(errors, nameof(RepairJob.LicensePlate), $"A rendszám legfeljebb {MaxLicensePlateLength} karakter lehet.");
            }

            if (!LicensePlateRules.IsValid(normalizedPlate))
            {
                AddError(errors, nameof(RepairJob.LicensePlate), LicensePlateRules.ValidationErrorMessage);
            }
        }

        if (!ManufactureYearAttribute.IsValidYear(manufactureYear, _timeProvider))
        {
            AddError(
                errors,
                nameof(RepairJob.ManufactureYear),
                $"A gyártási év {ManufactureYearAttribute.MinYear} és {currentYear} között lehet.");
        }

        if (!Enum.IsDefined(category))
        {
            AddError(errors, nameof(RepairJob.Category), "Érvényes munka kategória megadása kötelező.");
        }

        string normalizedIssue = issueDescription?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedIssue))
        {
            AddError(errors, nameof(RepairJob.IssueDescription), "A hibák rövid leírásának megadása kötelező.");
        }
        else if (normalizedIssue.Length > MaxIssueDescriptionLength)
        {
            AddError(
                errors,
                nameof(RepairJob.IssueDescription),
                $"A hibaleírás legfeljebb {MaxIssueDescriptionLength} karakter lehet.");
        }

        if (severity is < 1 or > 10)
        {
            AddError(errors, nameof(RepairJob.Severity), "A hiba súlyossága 1 és 10 közötti egész szám lehet.");
        }

        if (!Enum.IsDefined(status))
        {
            AddError(errors, nameof(RepairJob.Status), "Érvényes munka állapot megadása kötelező.");
        }

        string? normalizedRepairLog = NormalizeOptionalText(repairLog);
        if (normalizedRepairLog is not null && normalizedRepairLog.Length > MaxRepairLogLength)
        {
            AddError(errors, nameof(RepairJob.RepairLog), $"A javítási napló legfeljebb {MaxRepairLogLength} karakter lehet.");
        }

        if (status == RepairStatus.Completed && string.IsNullOrWhiteSpace(repairLog))
        {
            AddError(errors, nameof(RepairJob.RepairLog), "Befejezett állapothoz a javítási napló kitöltése kötelező.");
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal));
        }

        return new ValidatedJobFields(
            customerId,
            normalizedPlate,
            manufactureYear,
            category,
            normalizedIssue,
            severity,
            normalizedRepairLog,
            status);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out List<string>? messages))
        {
            messages = [];
            errors[key] = messages;
        }

        messages.Add(message);
    }

    private sealed record ValidatedJobFields(
        int CustomerId,
        string LicensePlate,
        int ManufactureYear,
        RepairCategory Category,
        string IssueDescription,
        int Severity,
        string? RepairLog,
        RepairStatus Status);
}
