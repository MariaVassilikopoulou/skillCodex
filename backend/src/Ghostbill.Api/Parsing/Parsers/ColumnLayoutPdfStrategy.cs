using System.Text.RegularExpressions;
using Ghostbill.Api.Parsing.Shared;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed partial class ColumnLayoutPdfStrategy : IPdfTransactionExtractionStrategy
{
    private const double RowTolerance = 2.5;
    private const double BookingDateLeft = 145;
    private const double BookingDateRight = 205;
    private const double TransactionDateLeft = 205;
    private const double TransactionDateRight = 260;
    private const double ValueDateLeft = 260;
    private const double ValueDateRight = 312;
    private const double DescriptionLeft = 312;
    private const double DescriptionRight = 438;
    private const double AmountLeft = 438;
    private const double AmountRight = 490;
    private readonly PdfRowFilter _pdfRowFilter;

    public ColumnLayoutPdfStrategy(PdfRowFilter pdfRowFilter)
    {
        _pdfRowFilter = pdfRowFilter;
    }

    public string Name => "ColumnLayout";

    public bool TryExtract(PdfDocument document, out IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(document);

        var extractedRows = new List<IReadOnlyList<string>>();

        for (var pageNumber = 1; pageNumber <= document.NumberOfPages; pageNumber++)
        {
            var page = document.GetPage(pageNumber);
            var words = page.GetWords()
                .Where(static word => word.BoundingBox.Left >= 141)
                .OrderByDescending(static word => word.BoundingBox.Bottom)
                .ThenBy(static word => word.BoundingBox.Left)
                .ToArray();

            if (words.Length == 0)
            {
                continue;
            }

            foreach (var rowWords in GroupRows(words))
            {
                var bookingDate = CombineWords(rowWords, BookingDateLeft, BookingDateRight);
                var transactionDate = CombineWords(rowWords, TransactionDateLeft, TransactionDateRight);
                var valueDate = CombineWords(rowWords, ValueDateLeft, ValueDateRight);
                var description = CombineWords(rowWords, DescriptionLeft, DescriptionRight);
                var amount = CombineWords(rowWords, AmountLeft, AmountRight);
                var date = FirstNonEmpty(transactionDate, bookingDate, valueDate);

                if (string.IsNullOrWhiteSpace(date) ||
                    string.IsNullOrWhiteSpace(description) ||
                    string.IsNullOrWhiteSpace(amount) ||
                    !DateRegex().IsMatch(date) ||
                    _pdfRowFilter.LooksLikeHeader(description) ||
                    _pdfRowFilter.LooksLikeNoise(description))
                {
                    continue;
                }

                extractedRows.Add([date, description, amount]);
            }
        }

        rows = extractedRows;
        return rows.Count > 0;
    }

    private static IEnumerable<IReadOnlyList<Word>> GroupRows(IReadOnlyList<Word> words)
    {
        var rows = new List<List<Word>>();

        foreach (var word in words)
        {
            var wordY = word.BoundingBox.Bottom;
            var existingRow = rows.FirstOrDefault(row => Math.Abs(row[0].BoundingBox.Bottom - wordY) <= RowTolerance);
            if (existingRow is null)
            {
                rows.Add([word]);
                continue;
            }

            existingRow.Add(word);
        }

        return rows.Select(static row => row.OrderBy(static word => word.BoundingBox.Left).ToArray());
    }

    private static string CombineWords(IEnumerable<Word> words, double left, double right)
    {
        return string.Join(
            " ",
            words
                .Where(word => word.BoundingBox.Left >= left && word.BoundingBox.Left < right)
                .Select(static word => word.Text.Trim())
                .Where(static text => !string.IsNullOrWhiteSpace(text)))
            .Trim();
    }

    private static string FirstNonEmpty(params string[] values)
    {
        return values.FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex DateRegex();
}
