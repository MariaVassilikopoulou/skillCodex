using Ghostbill.Api.Parsing.Shared;
using Ghostbill.Api.Models;
using Ghostbill.Api.Parsing.Abstractions;
using UglyToad.PdfPig;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed class PdfParsingService : ITransactionFileParser
{
    private readonly RowMaterializationService _rowMaterializationService;
    private readonly IReadOnlyList<IPdfTransactionExtractionStrategy> _strategies;

    public PdfParsingService(
        RowMaterializationService rowMaterializationService,
        PdfRowFilter pdfRowFilter)
        : this(
            rowMaterializationService,
            [
                new ColumnLayoutPdfStrategy(pdfRowFilter),
                new SequentialTablePdfStrategy(pdfRowFilter),
                new RegexRowPdfStrategy(pdfRowFilter),
            ])
    {
    }

    public PdfParsingService(
        RowMaterializationService rowMaterializationService,
        IReadOnlyList<IPdfTransactionExtractionStrategy> strategies)
    {
        _rowMaterializationService = rowMaterializationService;
        _strategies = strategies;
    }

    public bool CanHandle(string extension)
    {
        return string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Transaction> Parse(Stream stream, string fileName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var document = PdfDocument.Open(stream);

        foreach (var strategy in _strategies)
        {
            if (!strategy.TryExtract(document, out var rows) || rows.Count == 0)
            {
                continue;
            }

            var deduplicatedRows = DeduplicateRows(rows);
            var transactions = _rowMaterializationService.Materialize(
                deduplicatedRows,
                0,
                (DateIndex: 0, DescriptionIndex: 1, AmountIndex: 2));

            if (transactions.Count == 0)
            {
                throw new FormatException("PARSE_ERROR: No parseable transaction rows were extracted from the PDF.");
            }

            return transactions;
        }

        throw new FormatException("PARSE_ERROR: No machine-readable transaction rows were found in the PDF.");
    }

    private static IReadOnlyList<IReadOnlyList<string>> DeduplicateRows(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var results = new List<IReadOnlyList<string>>();

        foreach (var row in rows)
        {
            if (row.Count < 3)
            {
                continue;
            }

            var key = string.Join('\u001F', row);
            if (!seen.Add(key))
            {
                continue;
            }

            results.Add(row);
        }

        return results;
    }
}
