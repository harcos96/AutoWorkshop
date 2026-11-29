using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Contracts.RepairJobs;

// Csak állapot és opcionális napló frissítése (PATCH kéréshez)
public sealed class UpdateRepairJobStatusRequest : IValidatableObject
{
    [Display(Name = "Munka állapota")]
    [JsonRequired]
    [EnumDataType(typeof(RepairStatus), ErrorMessage = "Érvényes munka állapot megadása kötelező.")]
    public RepairStatus Status { get; set; }

    [Display(Name = "Javítási napló")]
    [StringLength(2000, ErrorMessage = "A javítási napló legfeljebb 2000 karakter lehet.")]
    public string? RepairLog { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status == RepairStatus.Completed && string.IsNullOrWhiteSpace(RepairLog))
        {
            yield return new ValidationResult(
                "Befejezett állapothoz a javítási napló kitöltése kötelező.",
                [nameof(RepairLog)]);
        }
    }
}
