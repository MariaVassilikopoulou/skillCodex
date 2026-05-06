namespace Ghostbill.Api.Parsing.Shared;

public sealed class ColumnMappingService
{
    public (int DateIndex, int DescriptionIndex, int AmountIndex) MapColumns(IReadOnlyList<string> headerRow)
    {
        ArgumentNullException.ThrowIfNull(headerRow);

        var dateIndex = -1;
        var descriptionIndex = -1;
        var amountIndex = -1;

        for (var index = 0; index < headerRow.Count; index++)
        {
            var normalized = HeaderNormalization.Normalize(headerRow[index]);

            if (dateIndex < 0 && ParsingAliases.Date.Contains(normalized))
            {
                dateIndex = index;
            }

            if (descriptionIndex < 0 && ParsingAliases.Description.Contains(normalized))
            {
                descriptionIndex = index;
            }

            if (amountIndex < 0 && ParsingAliases.Amount.Contains(normalized))
            {
                amountIndex = index;
            }
        }

        if (dateIndex < 0 || descriptionIndex < 0 || amountIndex < 0)
        {
            throw new FormatException("The header row could not be mapped to date, description, and amount columns.");
        }

        return (dateIndex, descriptionIndex, amountIndex);
    }
}
