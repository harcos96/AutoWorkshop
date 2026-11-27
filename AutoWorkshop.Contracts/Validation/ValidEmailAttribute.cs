using System.ComponentModel.DataAnnotations;
using System.Net.Mail;

namespace AutoWorkshop.Contracts.Validation;

/// <summary>
/// Validates that a string is a non-whitespace, syntactically valid email address with a qualified domain.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidEmailAttribute : ValidationAttribute
{
    public ValidEmailAttribute()
        : base("Érvényes e-mail címet adjon meg (pl. nev@pelda.hu).")
    {
    }

    public static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string trimmed = value.Trim();
        if (trimmed.Any(char.IsWhiteSpace))
        {
            return false;
        }

        if (!MailAddress.TryCreate(trimmed, out MailAddress? parsed) ||
            !string.Equals(parsed.Address, trimmed, StringComparison.Ordinal))
        {
            return false;
        }

        int atIndex = trimmed.IndexOf('@');
        if (atIndex <= 0 || atIndex != trimmed.LastIndexOf('@'))
        {
            return false;
        }

        string domain = trimmed[(atIndex + 1)..];
        if (domain.Length < 4 ||
            domain.StartsWith('.') ||
            domain.EndsWith('.') ||
            domain.StartsWith('-') ||
            domain.EndsWith('-') ||
            domain.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        int lastDotIndex = domain.LastIndexOf('.');
        if (lastDotIndex <= 0)
        {
            return false;
        }

        string tld = domain[(lastDotIndex + 1)..];
        return tld.Length >= 2 && tld.All(char.IsLetter);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || (value is string raw && string.IsNullOrWhiteSpace(raw)))
        {
            return ValidationResult.Success;
        }

        if (value is string email && IsValidEmail(email))
        {
            return ValidationResult.Success;
        }

        string[]? memberNames = string.IsNullOrEmpty(validationContext.MemberName)
            ? null
            : [validationContext.MemberName];

        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), memberNames);
    }
}
