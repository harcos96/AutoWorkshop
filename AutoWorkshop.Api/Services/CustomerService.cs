using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Api.Mapping;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.Validation;

namespace AutoWorkshop.Api.Services;

/// <summary>
/// Domain service enforcing customer validation, trimming, and CRUD workflows.
/// </summary>
public sealed class CustomerService : ICustomerService
{
    private const int MaxFullNameLength = 200;
    private const int MaxAddressLength = 300;
    private const int MaxEmailLength = 254;

    private readonly ICustomerRepository _customerRepository;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        ICustomerRepository customerRepository,
        ILogger<CustomerService> logger)
    {
        ArgumentNullException.ThrowIfNull(customerRepository);
        ArgumentNullException.ThrowIfNull(logger);
        _customerRepository = customerRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Customer> customers = await _customerRepository.GetAllAsync(cancellationToken);
        return customers.Select(customer => customer.ToDto()).ToArray();
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        Customer customer = await _customerRepository.GetByIdAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new EntityNotFoundException("ügyfél", id);

        return customer.ToDto();
    }

    public async Task<CustomerDto> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        (string fullName, string address, string email) =
            ValidateAndNormalize(request.FullName, request.Address, request.Email);

        Customer customer = new()
        {
            FullName = fullName,
            Address = address,
            Email = email
        };

        Customer created = await _customerRepository.AddAsync(customer, cancellationToken);
        _logger.LogInformation("Created customer {CustomerId}.", created.Id);
        return created.ToDto();
    }

    public async Task<CustomerDto> UpdateAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        (string fullName, string address, string email) =
            ValidateAndNormalize(request.FullName, request.Address, request.Email);

        Customer existing = await _customerRepository.GetByIdAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new EntityNotFoundException("ügyfél", id);

        existing.FullName = fullName;
        existing.Address = address;
        existing.Email = email;

        await _customerRepository.UpdateAsync(existing, cancellationToken);
        _logger.LogInformation("Updated customer {CustomerId}.", existing.Id);
        return existing.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        Customer existing = await _customerRepository.GetByIdAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new EntityNotFoundException("ügyfél", id);

        await _customerRepository.DeleteAsync(existing, cancellationToken);
        _logger.LogInformation("Deleted customer {CustomerId}.", existing.Id);
    }

    private static (string FullName, string Address, string Email) ValidateAndNormalize(
        string? fullName,
        string? address,
        string? email)
    {
        Dictionary<string, List<string>> errors = new(StringComparer.Ordinal);

        string normalizedFullName = fullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedFullName))
        {
            AddError(errors, nameof(Customer.FullName), "Az ügyfél nevének megadása kötelező.");
        }
        else if (normalizedFullName.Length > MaxFullNameLength)
        {
            AddError(errors, nameof(Customer.FullName), $"Az ügyfél neve legfeljebb {MaxFullNameLength} karakter lehet.");
        }

        string normalizedAddress = address?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedAddress))
        {
            AddError(errors, nameof(Customer.Address), "A lakcím megadása kötelező.");
        }
        else if (normalizedAddress.Length > MaxAddressLength)
        {
            AddError(errors, nameof(Customer.Address), $"A lakcím legfeljebb {MaxAddressLength} karakter lehet.");
        }

        string normalizedEmail = email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            AddError(errors, nameof(Customer.Email), "Az e-mail cím megadása kötelező.");
        }
        else
        {
            if (normalizedEmail.Length > MaxEmailLength)
            {
                AddError(errors, nameof(Customer.Email), $"Az e-mail cím legfeljebb {MaxEmailLength} karakter lehet.");
            }

            if (!ValidEmailAttribute.IsValidEmail(normalizedEmail))
            {
                AddError(errors, nameof(Customer.Email), "Érvényes e-mail címet adjon meg (pl. nev@pelda.hu).");
            }
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal));
        }

        return (normalizedFullName, normalizedAddress, normalizedEmail);
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out List<string>? messages))
        {
            messages = [];
            errors[key] = messages;
        }

        messages.Add(message);
    }
}
