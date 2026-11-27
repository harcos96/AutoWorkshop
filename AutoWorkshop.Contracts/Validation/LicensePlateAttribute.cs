using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Validation;

/// <summary>
/// Validates vehicle license plates using <see cref="LicensePlateRules"/>.
/// </summary>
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
