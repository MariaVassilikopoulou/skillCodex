using Ghostbill.Api.Parsing.Parsers;
using Ghostbill.Api.Parsing.Shared;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Ghostbill.Api.Tests.Parsing;

public sealed class PdfParsingServiceTests
{
    private static readonly RowMaterializationService RowMaterializationService =
        new(new ValueParsingService());

    [Fact]
    public void Parse_UsesStrategyPrecedence_WhenMultipleStrategiesCouldReturnRows()
    {
        using var stream = BuildPdf(["2026-01-01 NETFLIX -149"]);
        var sequentialRows = new List<IReadOnlyList<string>>
        {
            new[] { "2026-01-01", "Sequential Merchant", "-149" },
        };
        var regexRows = new List<IReadOnlyList<string>>
        {
            new[] { "2026-01-01", "Regex Merchant", "-199" },
        };
        var service = new PdfParsingService(
            RowMaterializationService,
            [
                new FakePdfStrategy("ColumnLayout", Array.Empty<IReadOnlyList<string>>()),
                new FakePdfStrategy("SequentialTable", sequentialRows),
                new FakePdfStrategy("RegexRow", regexRows),
            ]);

        var transactions = service.Parse(stream, "transactions.pdf");

        Assert.Single(transactions);
        Assert.Equal("Sequential Merchant", transactions[0].Description);
    }

    [Fact]
    public void Parse_ThrowsParseError_ForMachineReadablePdfWithNoRows()
    {
        using var stream = BuildPdf([]);
        var service = new PdfParsingService(
            RowMaterializationService,
            new PdfRowFilter());

        var exception = Assert.Throws<FormatException>(() => service.Parse(stream, "blank.pdf"));

        Assert.Contains("PARSE_ERROR", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_DoesNotMixRowsFromLaterStrategies_WhenFirstStrategyWins()
    {
        using var stream = BuildPdf(["2026-01-01 PAGE ONE", "2026-02-01 PAGE TWO"]);
        var firstWinnerRows = new List<IReadOnlyList<string>>
        {
            new[] { "2026-01-01", "Winner Row", "-149" },
        };
        var laterRows = new List<IReadOnlyList<string>>
        {
            new[] { "2026-02-01", "Later Strategy Row", "-399" },
        };
        var service = new PdfParsingService(
            RowMaterializationService,
            [
                new FakePdfStrategy("ColumnLayout", firstWinnerRows),
                new FakePdfStrategy("SequentialTable", laterRows),
                new FakePdfStrategy("RegexRow", laterRows),
            ]);

        var transactions = service.Parse(stream, "transactions.pdf");

        Assert.Single(transactions);
        Assert.Equal("Winner Row", transactions[0].Description);
    }

    private static MemoryStream BuildPdf(IReadOnlyList<string> lines)
    {
        using var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4, true);

        var currentY = 780m;
        foreach (var line in lines)
        {
            page.AddText(line, 12, new PdfPoint(60, currentY), font);
            currentY -= 18;
        }

        return new MemoryStream(builder.Build());
    }

    private sealed class FakePdfStrategy : IPdfTransactionExtractionStrategy
    {
        private readonly IReadOnlyList<IReadOnlyList<string>> _rows;

        public FakePdfStrategy(string name, IReadOnlyList<IReadOnlyList<string>> rows)
        {
            Name = name;
            _rows = rows;
        }

        public string Name { get; }

        public bool TryExtract(UglyToad.PdfPig.PdfDocument document, out IReadOnlyList<IReadOnlyList<string>> rows)
        {
            rows = _rows;
            return rows.Count > 0;
        }
    }
}
