namespace AutoWorkshop.Contracts.Customers;

/// <summary>
/// Read model representing a registered workshop customer.
/// </summary>
public sealed record CustomerDto(
    int Id,
    string FullName,
    string Address,
    string Email);
