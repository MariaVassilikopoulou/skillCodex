namespace Ghostbill.Api.Parsing.Shared;

public sealed class HeaderDetectionService
{
    public int? DetectHeaderRow(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var scanLimit = Math.Min(20, rows.Count);
        for (var rowIndex = 0; rowIndex < scanLimit; rowIndex++)
        {
            var normalizedValues = rows[rowIndex]
                .Select(HeaderNormalization.Normalize)
                .ToArray();

            var hasDate = normalizedValues.Any(ParsingAliases.Date.Contains);
            var hasDescription = normalizedValues.Any(ParsingAliases.Description.Contains);
            var hasAmount = normalizedValues.Any(ParsingAliases.Amount.Contains);

            var matches = (hasDate ? 1 : 0) + (hasDescription ? 1 : 0) + (hasAmount ? 1 : 0);
            if (matches >= 2)
            {
                return rowIndex;
            }
        }

        return null;
    }
}
