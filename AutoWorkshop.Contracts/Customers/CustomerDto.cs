namespace AutoWorkshop.Contracts.Customers;

// Ezt adja vissza az API egy ügyfélről (csak olvasható record)
public sealed record CustomerDto(
    int Id,
    string FullName,
    string Address,
    string Email);
