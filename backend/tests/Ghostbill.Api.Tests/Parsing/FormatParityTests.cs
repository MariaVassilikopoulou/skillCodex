using System.Text;
using ClosedXML.Excel;
using Ghostbill.Api.Analysis;
using Ghostbill.Api.Parsing.Parsers;
using Ghostbill.Api.Parsing.Shared;

namespace Ghostbill.Api.Tests.Parsing;

public sealed class FormatParityTests
{
    private readonly RecurringExpenseAnalysisService _analysisService = new();
    private readonly CsvParsingService _csvParsingService = new();
    private readonly ExcelParsingService _excelParsingService = new(
        new HeaderDetectionService(),
        new ColumnMappingService(),
        new RowMaterializationService(new ValueParsingService()));
    private readonly JsonParsingService _jsonParsingService = new(new ValueParsingService());

    [Fact]
    public void EquivalentCsvXlsxAndJsonInputs_ProduceEquivalentAnalysisOutput()
    {
        const string csv = """
            Date,Description,Amount
            2026-01-01,Netflix,-149
            2026-02-01,Netflix,-149
            2026-03-01,Netflix,-149
            2026-01-10,City Utilities,-399
            2026-02-10,City Utilities,-420
            2026-03-10,City Utilities,-410
            """;

        const string json = """
            [
              { "date": "2026-01-01", "description": "Netflix", "amount": -149 },
              { "date": "2026-02-01", "description": "Netflix", "amount": -149 },
              { "date": "2026-03-01", "description": "Netflix", "amount": -149 },
              { "date": "2026-01-10", "description": "City Utilities", "amount": -399 },
              { "date": "2026-02-10", "description": "City Utilities", "amount": -420 },
              { "date": "2026-03-10", "description": "City Utilities", "amount": -410 }
            ]
            """;

        var csvResult = _analysisService.Analyze(ParseCsv(csv));
        var xlsxResult = _analysisService.Analyze(ParseXlsx());
        var jsonResult = _analysisService.Analyze(ParseJson(json));

        AssertEquivalent(csvResult, xlsxResult);
        AssertEquivalent(csvResult, jsonResult);
    }

    private IReadOnlyList<Ghostbill.Api.Models.Transaction> ParseCsv(string csv)
    {
        var bytes = Encoding.UTF8.GetBytes(csv);
        using var stream = new MemoryStream(bytes);
        return _csvParsingService.Parse(stream, "transactions.csv");
    }

    private IReadOnlyList<Ghostbill.Api.Models.Transaction> ParseJson(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        using var stream = new MemoryStream(bytes);
        return _jsonParsingService.Parse(stream, "transactions.json");
    }

    private IReadOnlyList<Ghostbill.Api.Models.Transaction> ParseXlsx()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.AddWorksheet("Transactions");
        worksheet.Cell(1, 1).Value = "Date";
        worksheet.Cell(1, 2).Value = "Description";
        worksheet.Cell(1, 3).Value = "Amount";
        worksheet.Cell(2, 1).Value = "2026-01-01";
        worksheet.Cell(2, 2).Value = "Netflix";
        worksheet.Cell(2, 3).Value = -149m;
        worksheet.Cell(3, 1).Value = "2026-02-01";
        worksheet.Cell(3, 2).Value = "Netflix";
        worksheet.Cell(3, 3).Value = -149m;
        worksheet.Cell(4, 1).Value = "2026-03-01";
        worksheet.Cell(4, 2).Value = "Netflix";
        worksheet.Cell(4, 3).Value = -149m;
        worksheet.Cell(5, 1).Value = "2026-01-10";
        worksheet.Cell(5, 2).Value = "City Utilities";
        worksheet.Cell(5, 3).Value = -399m;
        worksheet.Cell(6, 1).Value = "2026-02-10";
        worksheet.Cell(6, 2).Value = "City Utilities";
        worksheet.Cell(6, 3).Value = -420m;
        worksheet.Cell(7, 1).Value = "2026-03-10";
        worksheet.Cell(7, 2).Value = "City Utilities";
        worksheet.Cell(7, 3).Value = -410m;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return _excelParsingService.Parse(stream, "transactions.xlsx");
    }

    private static void AssertEquivalent(
        Ghostbill.Api.Contracts.AnalysisResult expected,
        Ghostbill.Api.Contracts.AnalysisResult actual)
    {
        Assert.Equal(expected.TotalTransactionsAnalyzed, actual.TotalTransactionsAnalyzed);
        Assert.Equal(expected.TotalRecurringCharges, actual.TotalRecurringCharges);
        Assert.Equal(expected.Ghosts.Count, actual.Ghosts.Count);
        Assert.Equal(expected.Regulars.Count, actual.Regulars.Count);

        for (var index = 0; index < expected.Ghosts.Count; index++)
        {
            AssertGroupEquivalent(expected.Ghosts[index], actual.Ghosts[index]);
        }

        for (var index = 0; index < expected.Regulars.Count; index++)
        {
            AssertGroupEquivalent(expected.Regulars[index], actual.Regulars[index]);
        }
    }

    private static void AssertGroupEquivalent(
        Ghostbill.Api.Contracts.RecurringChargeSummary expected,
        Ghostbill.Api.Contracts.RecurringChargeSummary actual)
    {
        Assert.Equal(expected.Merchant, actual.Merchant);
        Assert.Equal(expected.Classification, actual.Classification);
        Assert.Equal(expected.TotalAmount, actual.TotalAmount);
        Assert.Equal(expected.AverageAmount, actual.AverageAmount);
        Assert.Equal(expected.Occurrences, actual.Occurrences);
        Assert.Equal(expected.CadenceDays, actual.CadenceDays);
        Assert.Equal(expected.FirstChargeDate, actual.FirstChargeDate);
        Assert.Equal(expected.LastChargeDate, actual.LastChargeDate);
        Assert.Equal(expected.Charges.Count, actual.Charges.Count);
        Assert.Equal(expected.Trend.Count, actual.Trend.Count);
    }
}
