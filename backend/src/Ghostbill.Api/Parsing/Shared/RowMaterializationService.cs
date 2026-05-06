using Ghostbill.Api.Models;

namespace Ghostbill.Api.Parsing.Shared;

public sealed class RowMaterializationService
{
    private readonly ValueParsingService _valueParsingService;

    public RowMaterializationService(ValueParsingService valueParsingService)
    {
        _valueParsingService = valueParsingService;
    }

    public IReadOnlyList<Transaction> Materialize(
        IReadOnlyList<IReadOnlyList<string>> rows,
        int startRowIndex,
        (int DateIndex, int DescriptionIndex, int AmountIndex) mapping,
        ICollection<string>? skippedReasons = null)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var transactions = new List<Transaction>();
        for (var rowIndex = startRowIndex; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            var requiredIndex = Math.Max(mapping.DateIndex, Math.Max(mapping.DescriptionIndex, mapping.AmountIndex));
            if (row.Count <= requiredIndex)
            {
                skippedReasons?.Add($"Row {rowIndex} did not contain all mapped columns.");
                continue;
            }

            try
            {
                transactions.Add(new Transaction
                {
                    Date = _valueParsingService.ParseDate(row[mapping.DateIndex]),
                    Description = row[mapping.DescriptionIndex] ?? string.Empty,
                    Amount = _valueParsingService.ParseAmount(row[mapping.AmountIndex]),
                });
            }
            catch (FormatException exception)
            {
                skippedReasons?.Add($"Row {rowIndex} skipped: {exception.Message}");
            }
        }

        return transactions;
    }
}
