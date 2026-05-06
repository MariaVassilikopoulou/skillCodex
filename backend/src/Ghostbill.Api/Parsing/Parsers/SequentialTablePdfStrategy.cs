using System.Text.RegularExpressions;
using Ghostbill.Api.Parsing.Shared;
using UglyToad.PdfPig;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed partial class SequentialTablePdfStrategy : IPdfTransactionExtractionStrategy
{
    private readonly PdfRowFilter _pdfRowFilter;

    public SequentialTablePdfStrategy(PdfRowFilter pdfRowFilter)
    {
        _pdfRowFilter = pdfRowFilter;
    }

    public string Name => "SequentialTable";

    public bool TryExtract(PdfDocument document, out IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(document);

        var extractedRows = new List<IReadOnlyList<string>>();

        for (var pageNumber = 1; pageNumber <= document.NumberOfPages; pageNumber++)
        {
            var pageText = document.GetPage(pageNumber).Text;
            if (!AnyDateRegex().IsMatch(pageText))
            {
                continue;
            }

            foreach (Match match in SequentialRecordRegex().Matches(pageText))
            {
                var description = NormalizeDescription(match.Groups["description"].Value);
                if (string.IsNullOrWhiteSpace(description) ||
                    _pdfRowFilter.LooksLikeHeader(description) ||
                    _pdfRowFilter.LooksLikeNoise(description))
                {
                    continue;
                }

                extractedRows.Add(
                [
                    match.Groups["date"].Value,
                    description,
                    NormalizeAmount(match.Groups["amount"].Value, match.Groups["type"].Value),
                ]);
            }
        }

        rows = extractedRows;
        return rows.Count > 0;
    }

    private static string NormalizeDescription(string description)
    {
        return WhitespaceRegex().Replace(description, " ").Trim();
    }

    private static string NormalizeAmount(string amount, string type)
    {
        var normalized = amount.Trim();
        if (normalized.StartsWith('+') || normalized.StartsWith('-') || normalized.StartsWith('('))
        {
            return normalized;
        }

        return string.Equals(type, "Debit", StringComparison.Ordinal)
            ? $"-{normalized}"
            : normalized;
    }

    [GeneratedRegex(@"\d{4}-\d{2}-\d{2}", RegexOptions.CultureInvariant)]
    private static partial Regex AnyDateRegex();

    [GeneratedRegex(@"(?<date>\d{4}-\d{2}-\d{2})(?<description>.*?)(?<transactionId>TXN\d+)(?<type>Debit|Credit)(?<amount>[\+\-]?\d[\d,\.]*)(?<currency>[A-Z]{3})(?<balance>[\+\-]?\d[\d,\.]*)(?=(?:\d{4}-\d{2}-\d{2})|$)", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex SequentialRecordRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();
}
