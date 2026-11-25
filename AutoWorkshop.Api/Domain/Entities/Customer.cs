namespace AutoWorkshop.Api.Domain.Entities;

/// <summary>
/// Persisted workshop customer entity with a one-to-many relationship to repair jobs.
/// </summary>
public class Customer
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public ICollection<RepairJob> RepairJobs { get; set; } = new List<RepairJob>();
}
