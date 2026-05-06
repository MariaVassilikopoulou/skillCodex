using ClosedXML.Excel;
using Ghostbill.Api.Models;
using Ghostbill.Api.Parsing.Abstractions;
using Ghostbill.Api.Parsing.Shared;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed class ExcelParsingService : ITransactionFileParser
{
    private readonly HeaderDetectionService _headerDetectionService;
    private readonly ColumnMappingService _columnMappingService;
    private readonly RowMaterializationService _rowMaterializationService;

    public ExcelParsingService(
        HeaderDetectionService headerDetectionService,
        ColumnMappingService columnMappingService,
        RowMaterializationService rowMaterializationService)
    {
        _headerDetectionService = headerDetectionService;
        _columnMappingService = columnMappingService;
        _rowMaterializationService = rowMaterializationService;
    }

    public bool CanHandle(string extension)
    {
        return string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Transaction> Parse(Stream stream, string fileName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet(1);
        var range = worksheet.RangeUsed();
        if (range is null)
        {
            return [];
        }

        var columnCount = range.ColumnCount();
        var rows = range.RowsUsed()
            .Select(row =>
                row.Cells(1, columnCount)
                    .Select(cell => cell.GetFormattedString())
                    .ToArray() as IReadOnlyList<string>)
            .ToArray();

        if (rows.Length == 0)
        {
            return [];
        }

        if (columnCount < 3)
        {
            throw new FormatException("PARSE_ERROR: XLSX rows exposed fewer than 3 columns.");
        }

        var headerRowIndex = _headerDetectionService.DetectHeaderRow(rows);
        var mapping = headerRowIndex is int detectedHeaderRowIndex
            ? _columnMappingService.MapColumns(rows[detectedHeaderRowIndex])
            : (DateIndex: 0, DescriptionIndex: 1, AmountIndex: 2);

        var dataStartIndex = headerRowIndex is int headerIndex ? headerIndex + 1 : 0;
        return _rowMaterializationService.Materialize(rows, dataStartIndex, mapping);
    }
}
