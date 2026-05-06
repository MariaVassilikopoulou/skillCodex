using ClosedXML.Excel;
using Ghostbill.Api.Parsing.Parsers;
using Ghostbill.Api.Parsing.Shared;

namespace Ghostbill.Api.Tests.Parsing;

public sealed class ExcelParsingServiceTests
{
    private readonly ExcelParsingService _service = new(
        new HeaderDetectionService(),
        new ColumnMappingService(),
        new RowMaterializationService(new ValueParsingService()));

    [Fact]
    public void Parse_ParsesWorksheetWithHeaderAliases()
    {
        using var stream = BuildWorkbook(worksheet =>
        {
            worksheet.Cell(1, 1).Value = "Date";
            worksheet.Cell(1, 2).Value = "Description";
            worksheet.Cell(1, 3).Value = "Amount";
            worksheet.Cell(2, 1).Value = new DateTime(2026, 1, 1);
            worksheet.Cell(2, 2).Value = "Netflix";
            worksheet.Cell(2, 3).Value = -149m;
            worksheet.Cell(3, 1).Value = new DateTime(2026, 2, 1);
            worksheet.Cell(3, 2).Value = "Netflix";
            worksheet.Cell(3, 3).Value = -149m;
        });

        var transactions = _service.Parse(stream, "transactions.xlsx");

        Assert.Equal(2, transactions.Count);
        Assert.Equal("Netflix", transactions[0].Description);
    }

    [Fact]
    public void Parse_UsesPositionalFallbackWithoutHeader()
    {
        using var stream = BuildWorkbook(worksheet =>
        {
            worksheet.Cell(1, 1).Value = "2026-01-01";
            worksheet.Cell(1, 2).Value = "Spotify";
            worksheet.Cell(1, 3).Value = -129m;
            worksheet.Cell(2, 1).Value = "2026-02-01";
            worksheet.Cell(2, 2).Value = "Spotify";
            worksheet.Cell(2, 3).Value = -129m;
        });

        var transactions = _service.Parse(stream, "transactions.xlsx");

        Assert.Equal(2, transactions.Count);
        Assert.Equal(new DateTime(2026, 1, 1), transactions[0].Date);
    }

    private static MemoryStream BuildWorkbook(Action<IXLWorksheet> build)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.AddWorksheet("Transactions");
        build(worksheet);
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
