using System.Globalization;

namespace Grades;

/// <summary>Parses and validates a manually entered grade in Finnish or invariant notation.</summary>
public static class GradeParser
{
    public const string ErrorMessage = "Anna arvosana väliltä 4–10, esimerkiksi 6, 6+, 6−, 6½, 6,5 tai 6,75.";

    public static bool TryParse(string? input, out decimal grade)
    {
        grade = default;
        if (string.IsNullOrWhiteSpace(input)) return false;
        input = input.Trim();

        decimal value;
        if (input.EndsWith('½'))
        {
            if (!int.TryParse(input[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var whole)) return false;
            value = whole + 0.5m;
        }
        else if (input.EndsWith('+') || input.EndsWith('-') || input.EndsWith('−'))
        {
            var suffix = input[^1];
            if (!int.TryParse(input[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var whole)) return false;
            value = whole + (suffix == '+' ? 0.25m : -0.25m);
        }
        else
        {
            if (input.Contains(',') && input.Contains('.')) return false;
            var separatorIndex = input.IndexOfAny([',', '.']);
            if (separatorIndex == 0 || separatorIndex == input.Length - 1 ||
                (separatorIndex >= 0 && input.IndexOfAny([',', '.'], separatorIndex + 1) >= 0) ||
                input.Any(character => !char.IsAsciiDigit(character) && character != ',' && character != '.')) return false;
            var normalized = input.Replace(',', '.');
            if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) return false;
        }

        if (value < 4m || value > 10m || value * 4m != decimal.Truncate(value * 4m)) return false;
        grade = value;
        return true;
    }

    public static decimal Parse(string input) => TryParse(input, out var grade)
        ? grade
        : throw new ArgumentException(ErrorMessage, nameof(input));
}
