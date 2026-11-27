using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.Validation;

namespace AutoWorkshop.Contracts.RepairJobs;

/// <summary>
/// Request payload for registering a new repair job. New jobs always start in
/// <see cref="RepairStatus.Registered"/>.
/// </summary>
public sealed class CreateRepairJobRequest
{
    [Display(Name = "Ügyfél")]
    [Range(1, int.MaxValue, ErrorMessage = "Érvényes ügyfél kiválasztása kötelező.")]
    public int CustomerId { get; set; }

    [Display(Name = "Gépjármű rendszáma")]
    [NotWhiteSpace(ErrorMessage = "A rendszám megadása kötelező.")]
    [StringLength(20, ErrorMessage = "A rendszám legfeljebb 20 karakter lehet.")]
    [LicensePlate]
    public string LicensePlate { get; set; } = string.Empty;

    [Display(Name = "Gyártási év")]
    [ManufactureYear]
    public int ManufactureYear { get; set; }

    [Display(Name = "Munka kategóriája")]
    [JsonRequired]
    [EnumDataType(typeof(RepairCategory), ErrorMessage = "Érvényes munka kategória megadása kötelező.")]
    public RepairCategory Category { get; set; }

    [Display(Name = "Hibák rövid leírása")]
    [NotWhiteSpace(ErrorMessage = "A hibák rövid leírásának megadása kötelező.")]
    [StringLength(1000, ErrorMessage = "A hibaleírás legfeljebb 1000 karakter lehet.")]
    public string IssueDescription { get; set; } = string.Empty;

    [Display(Name = "Hiba súlyossága")]
    [Range(1, 10, ErrorMessage = "A hiba súlyossága 1 és 10 közötti egész szám lehet.")]
    public int Severity { get; set; }

    [Display(Name = "Javítási napló")]
    [StringLength(2000, ErrorMessage = "A javítási napló legfeljebb 2000 karakter lehet.")]
    public string? RepairLog { get; set; }
}
