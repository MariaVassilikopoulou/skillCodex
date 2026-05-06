using System.Globalization;

namespace Ghostbill.Api.Parsing.Shared;

public sealed class ValueParsingService
{
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd",
        "MM/dd/yyyy",
        "yyyy/MM/dd",
        "dd-MM-yyyy",
        "dd/MM/yyyy",
        "yyyyMMdd",
        "dd MMM yyyy",
        "dd MMMM yyyy",
        "MMM dd yyyy",
        "MMM d yyyy",
    ];

    private static readonly CultureInfo[] Cultures =
    [
        CultureInfo.InvariantCulture,
        CultureInfo.GetCultureInfo("sv-SE"),
        CultureInfo.GetCultureInfo("en-US"),
    ];

    public DateTime ParseDate(string value)
    {
        foreach (var culture in Cultures)
        {
            if (DateTime.TryParseExact(
                value,
                DateFormats,
                culture,
                DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces,
                out var parsedExact))
            {
                return parsedExact.Date;
            }

            if (DateTime.TryParse(
                value,
                culture,
                DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces,
                out var parsedFlexible))
            {
                return parsedFlexible.Date;
            }
        }

        throw new FormatException($"Could not parse date value '{value}'.");
    }

    public decimal ParseAmount(string value)
    {
        var normalized = (value ?? string.Empty)
            .Trim()
            .Replace("SEK", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("$", string.Empty, StringComparison.Ordinal)
            .Replace("€", string.Empty, StringComparison.Ordinal)
            .Replace("£", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("(", "-", StringComparison.Ordinal)
            .Replace(")", string.Empty, StringComparison.Ordinal);

        var lastComma = normalized.LastIndexOf(',');
        var lastDot = normalized.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            var decimalSeparator = lastComma > lastDot ? ',' : '.';
            var thousandSeparator = decimalSeparator == ',' ? "." : ",";

            normalized = normalized.Replace(thousandSeparator, string.Empty, StringComparison.Ordinal);
            if (decimalSeparator == ',')
            {
                normalized = normalized.Replace(',', '.');
            }
        }
        else if (lastComma >= 0)
        {
            var decimals = normalized.Length - lastComma - 1;
            normalized = decimals is 1 or 2
                ? normalized.Replace(',', '.')
                : normalized.Replace(",", string.Empty, StringComparison.Ordinal);
        }
        else if (lastDot >= 0)
        {
            var decimals = normalized.Length - lastDot - 1;
            if (decimals > 2)
            {
                normalized = normalized.Replace(".", string.Empty, StringComparison.Ordinal);
            }
        }

        if (decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
            CultureInfo.InvariantCulture,
            out var parsed))
        {
            return parsed;
        }

        throw new FormatException($"Could not parse amount value '{value}'.");
    }
}
