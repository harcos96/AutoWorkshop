using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Validation;

/// <summary>
/// Validates that a vehicle manufacture year is between 1900 and the current UTC year (inclusive).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ManufactureYearAttribute : ValidationAttribute
{
    public const int MinYear = 1900;

    public static bool IsValidYear(int year, TimeProvider? timeProvider = null)
    {
        int maxYear = (timeProvider ?? TimeProvider.System).GetUtcNow().Year;
        return year >= MinYear && year <= maxYear;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        TimeProvider timeProvider =
            validationContext.GetService(typeof(TimeProvider)) as TimeProvider
            ?? TimeProvider.System;

        int maxYear = timeProvider.GetUtcNow().Year;

        if (value is int year && year >= MinYear && year <= maxYear)
        {
            return ValidationResult.Success;
        }

        string message = string.IsNullOrWhiteSpace(ErrorMessage)
            ? $"A gyártási év {MinYear} és {maxYear} között lehet."
            : FormatErrorMessage(validationContext.DisplayName);

        string[]? memberNames = string.IsNullOrEmpty(validationContext.MemberName)
            ? null
            : [validationContext.MemberName];

        return new ValidationResult(message, memberNames);
    }
}
