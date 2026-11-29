using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Validation;

// Rendszám formátum validátor (üresre továbbengedi, azt a NotWhiteSpace fogja meg)
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class LicensePlateAttribute : ValidationAttribute
{
    public LicensePlateAttribute()
        : base(LicensePlateRules.ValidationErrorMessage)
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || (value is string raw && string.IsNullOrWhiteSpace(raw)))
        {
            return ValidationResult.Success;
        }

        if (value is string plate && LicensePlateRules.IsValid(plate))
        {
            return ValidationResult.Success;
        }

        string[]? memberNames = string.IsNullOrEmpty(validationContext.MemberName)
            ? null
            : [validationContext.MemberName];

        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), memberNames);
    }
}
