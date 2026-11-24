using System.Text.RegularExpressions;

namespace AutoWorkshop.Contracts.Validation;

/// <summary>
/// Centralizes license plate format validation and normalization rules so additional
/// regional formats can be plugged in cleanly without modifying domain services or UI forms.
/// </summary>
public static partial class LicensePlateRules
{
    public const string FormatDescription = "XXX-YYY (pl. ABC-123)";

    public const string ValidationErrorMessage =
        "A rendszám formátuma nem megfelelő. Elvárt formátum: XXX-YYY (pl. ABC-123).";

    [GeneratedRegex("^[A-Z]{3}-[0-9]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex ClassicHungarianPlateRegex();

    public static string Normalize(string licensePlate)
    {
        ArgumentNullException.ThrowIfNull(licensePlate);
        return licensePlate.Trim();
    }

    public static bool IsValid(string? licensePlate)
    {
        if (string.IsNullOrWhiteSpace(licensePlate))
        {
            return false;
        }

        string normalized = Normalize(licensePlate);
        return ClassicHungarianPlateRegex().IsMatch(normalized);
    }
}
