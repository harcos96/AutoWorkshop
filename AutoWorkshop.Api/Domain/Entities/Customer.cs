namespace AutoWorkshop.Api.Domain.Entities;

// Adatbázisban tárolt ügyfél entitás (egy ügyfélhez több javítási munka is tartozhat)
public class Customer
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public ICollection<RepairJob> RepairJobs { get; set; } = new List<RepairJob>();
}
