using System.Text.RegularExpressions;
using Ghostbill.Api.Parsing.Shared;
using UglyToad.PdfPig;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed partial class RegexRowPdfStrategy : IPdfTransactionExtractionStrategy
{
    private readonly PdfRowFilter _pdfRowFilter;

    public RegexRowPdfStrategy(PdfRowFilter pdfRowFilter)
    {
        _pdfRowFilter = pdfRowFilter;
    }

    public string Name => "RegexRow";

    public bool TryExtract(PdfDocument document, out IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(document);

        var extractedRows = new List<IReadOnlyList<string>>();

        for (var pageNumber = 1; pageNumber <= document.NumberOfPages; pageNumber++)
        {
            var page = document.GetPage(pageNumber);
            var rawLines = page.Text
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var line in rawLines)
            {
                AddMatches(extractedRows, TransactionLineRegex().Matches(line));
            }

            var normalizedPageText = WhitespaceRegex().Replace(page.Text, " ").Trim();
            AddMatches(extractedRows, TransactionLineRegex().Matches(normalizedPageText));
        }

        rows = extractedRows;
        return rows.Count > 0;
    }

    private void AddMatches(ICollection<IReadOnlyList<string>> results, MatchCollection matches)
    {
        foreach (Match match in matches)
        {
            var description = WhitespaceRegex().Replace(match.Groups["description"].Value, " ").Trim();
            if (string.IsNullOrWhiteSpace(description) ||
                _pdfRowFilter.LooksLikeHeader(description) ||
                _pdfRowFilter.LooksLikeNoise(description))
            {
                continue;
            }

            results.Add(
            [
                match.Groups["date"].Value.Trim(),
                description,
                match.Groups["amount"].Value.Trim(),
            ]);
        }
    }

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"(?<date>\d{4}[-/]\d{2}[-/]\d{2}|\d{2}[-/]\d{2}[-/]\d{4}|[A-Za-z]{3}\s+\d{1,2},?\s+\d{4})\s+(?<description>[A-Za-z][A-Za-z\s&'\-]+?)\s+(?<amount>\(?-?[$€£]?\d[\d,\.]*\)?)\s*(?=(?:\d{4}[-/]\d{2}[-/]\d{2}|\d{2}[-/]\d{2}[-/]\d{4}|[A-Za-z]{3}\s+\d{1,2},?\s+\d{4})|$)", RegexOptions.CultureInvariant)]
    private static partial Regex TransactionLineRegex();
}
