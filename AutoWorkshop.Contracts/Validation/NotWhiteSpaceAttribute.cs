using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Validation;

// Nem enged üres vagy csupa szóköz szöveget a kötelező mezőknél
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NotWhiteSpaceAttribute : ValidationAttribute
{
    public NotWhiteSpaceAttribute()
        : base("A mező kitöltése kötelező, és nem tartalmazhat kizárólag szóközöket.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string text && !string.IsNullOrWhiteSpace(text))
        {
            return ValidationResult.Success;
        }

        string[]? memberNames = string.IsNullOrEmpty(validationContext.MemberName)
            ? null
            : [validationContext.MemberName];

        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), memberNames);
    }
}
