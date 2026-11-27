using System.Text.RegularExpressions;

namespace AutoWorkshop.Contracts.Validation;

/// <summary>
/// Centralizes Hungarian license plate format validation and normalization rules,
/// supporting both classic (<c>XXX-YYY</c>) and modern 2022+ (<c>XX XX-YYY</c>) plates.
/// </summary>
public static partial class LicensePlateRules
{
    public const string FormatDescription = "XXX-YYY (pl. ABC-123) vagy XX XX-YYY (pl. AA BB-123)";

    public const string ValidationErrorMessage =
        "A rendszám formátuma nem megfelelő. Elvárt formátum: XXX-YYY (pl. ABC-123) vagy XX XX-YYY (pl. AA BB-123).";

    [GeneratedRegex("^[A-Z]{3}-[0-9]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex ClassicHungarianPlateRegex();

    [GeneratedRegex("^[A-Z]{2} [A-Z]{2}-[0-9]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex ModernHungarianPlateRegex();

    [GeneratedRegex(" +", RegexOptions.CultureInvariant)]
    private static partial Regex MultipleSpacesRegex();

    public static string Normalize(string licensePlate)
    {
        ArgumentNullException.ThrowIfNull(licensePlate);
        string trimmed = licensePlate.Trim(' ');
        return MultipleSpacesRegex().Replace(trimmed, " ");
    }

    public static bool IsClassicFormat(string? licensePlate)
    {
        if (string.IsNullOrWhiteSpace(licensePlate) || ContainsDisallowedWhitespace(licensePlate))
        {
            return false;
        }

        return ClassicHungarianPlateRegex().IsMatch(Normalize(licensePlate));
    }

    public static bool IsModernFormat(string? licensePlate)
    {
        if (string.IsNullOrWhiteSpace(licensePlate) || ContainsDisallowedWhitespace(licensePlate))
        {
            return false;
        }

        return ModernHungarianPlateRegex().IsMatch(Normalize(licensePlate));
    }

    public static bool IsValid(string? licensePlate)
    {
        if (string.IsNullOrWhiteSpace(licensePlate) || ContainsDisallowedWhitespace(licensePlate))
        {
            return false;
        }

        string normalized = Normalize(licensePlate);
        return ClassicHungarianPlateRegex().IsMatch(normalized)
            || ModernHungarianPlateRegex().IsMatch(normalized);
    }

    private static bool ContainsDisallowedWhitespace(string value)
    {
        foreach (char ch in value)
        {
            if (char.IsWhiteSpace(ch) && ch != ' ')
            {
                return true;
            }
        }

        return false;
    }
}
