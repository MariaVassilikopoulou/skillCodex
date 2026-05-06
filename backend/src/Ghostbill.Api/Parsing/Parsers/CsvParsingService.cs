using System.Text;
using Ghostbill.Api.Models;
using Ghostbill.Api.Parsing.Shared;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed class CsvParsingService
{
    private static readonly UTF8Encoding Utf8Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private readonly HeaderDetectionService _headerDetectionService = new();
    private readonly ColumnMappingService _columnMappingService = new();
    private readonly ValueParsingService _valueParsingService = new();

    static CsvParsingService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public IReadOnlyList<Transaction> Parse(Stream stream, string fileName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var csvText = DecodeCsvText(stream);
        var parsedRows = ParseRows(csvText).ToArray();
        if (parsedRows.Length == 0)
        {
            return [];
        }

        var delimiter = DetectDelimiter(parsedRows);
        var rows = parsedRows
            .Select(line => ParseCsvLine(line, delimiter))
            .Where(static row => row.Any(static value => !string.IsNullOrWhiteSpace(value)))
            .ToArray();

        if (rows.Length == 0)
        {
            return [];
        }

        var maxColumns = rows.Max(static row => row.Count);
        if (maxColumns < 3)
        {
            throw new FormatException("PARSE_ERROR: CSV rows exposed fewer than 3 columns after delimiter detection.");
        }

        var headerRowIndex = _headerDetectionService.DetectHeaderRow(rows);
        var mapping = headerRowIndex is int detectedHeaderRowIndex
            ? _columnMappingService.MapColumns(rows[detectedHeaderRowIndex])
            : (DateIndex: 0, DescriptionIndex: 1, AmountIndex: 2);

        var dataStartIndex = headerRowIndex is int headerIndex ? headerIndex + 1 : 0;
        var transactions = new List<Transaction>();

        for (var rowIndex = dataStartIndex; rowIndex < rows.Length; rowIndex++)
        {
            var row = rows[rowIndex];
            if (row.Count <= Math.Max(mapping.DateIndex, Math.Max(mapping.DescriptionIndex, mapping.AmountIndex)))
            {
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
            catch (FormatException)
            {
                continue;
            }
        }

        return transactions;
    }

    private static string DecodeCsvText(Stream stream)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        var bytes = buffer.ToArray();

        try
        {
            return Utf8Strict.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1252).GetString(bytes);
        }
    }

    private static IReadOnlyList<string> ParseRows(string csvText)
    {
        return csvText
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .Select(static line => line.Trim())
            .Where(static line => !string.IsNullOrWhiteSpace(line))
            .ToArray();
    }

    private static char DetectDelimiter(IReadOnlyList<string> nonEmptyLines)
    {
        var sample = nonEmptyLines.Take(12).ToArray();
        var candidates = new[] { ';', ',', '\t' }
            .Select(delimiter => EvaluateDelimiter(delimiter, sample))
            .ToArray();

        var bestCandidate = candidates
            .OrderByDescending(static candidate => candidate.MultiColumnRows)
            .ThenByDescending(static candidate => candidate.AverageColumns)
            .ThenBy(static candidate => candidate.Variability)
            .First();

        return bestCandidate.MultiColumnRows > 0 ? bestCandidate.Delimiter : ',';
    }

    private static DelimiterCandidate EvaluateDelimiter(char delimiter, IReadOnlyList<string> sample)
    {
        var parsedRows = sample
            .Select(line => ParseCsvLine(line, delimiter))
            .ToArray();

        var columnCounts = parsedRows
            .Select(static row => row.Count)
            .ToArray();

        return new DelimiterCandidate(
            delimiter,
            parsedRows.Count(static row => row.Count >= 3),
            columnCounts.Length == 0 ? 0 : columnCounts.Average(),
            columnCounts.Length == 0 ? int.MaxValue : columnCounts.Max() - columnCounts.Min());
    }

    private static List<string> ParseCsvLine(string line, char delimiter)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];

            if (character == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Append('"');
                    index++;
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (character == delimiter && !inQuotes)
            {
                values.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }

            current.Append(character);
        }

        values.Add(current.ToString().Trim());
        return values;
    }

    private sealed record DelimiterCandidate(
        char Delimiter,
        int MultiColumnRows,
        double AverageColumns,
        int Variability);
}
