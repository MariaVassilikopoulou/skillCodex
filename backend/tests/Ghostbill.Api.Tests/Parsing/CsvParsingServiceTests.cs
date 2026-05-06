using System.Text;
using Ghostbill.Api.Parsing.Parsers;

namespace Ghostbill.Api.Tests.Parsing;

public sealed class CsvParsingServiceTests
{
    private readonly CsvParsingService _service = new();

    [Fact]
    public void Parse_ParsesCommaDelimitedCsv()
    {
        const string csv = """
            Date,Description,Amount
            2026-01-01,Netflix,-149
            2026-02-01,Netflix,-149
            """;

        var transactions = Parse(csv);

        Assert.Equal(2, transactions.Count);
        Assert.Equal("Netflix", transactions[0].Description);
        Assert.Equal(-149m, transactions[0].Amount);
    }

    [Fact]
    public void Parse_ParsesSemicolonDelimitedCsv()
    {
        const string csv = """
            Date;Description;Amount
            2026-01-01;City Utilities;-399
            2026-02-01;City Utilities;-420
            """;

        var transactions = Parse(csv);

        Assert.Equal(2, transactions.Count);
        Assert.Equal(-420m, transactions[1].Amount);
    }

    [Fact]
    public void Parse_ParsesCsvWithLeadingMetadataRow()
    {
        const string csv = """
            Transactions export
            Date,Description,Amount
            2026-01-01,Spotify,-129
            2026-02-01,Spotify,-129
            """;

        var transactions = Parse(csv);

        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, transaction => Assert.Equal("Spotify", transaction.Description));
    }

    [Fact]
    public void Parse_ParsesQuotedFieldsContainingDelimiters()
    {
        const string csv = """
            Date,Description,Amount
            2026-01-01,"Acme, Inc.",-199
            2026-02-01,"Acme ""Plus"", Inc.",-199
            """;

        var transactions = Parse(csv);

        Assert.Equal(2, transactions.Count);
        Assert.Equal("Acme, Inc.", transactions[0].Description);
        Assert.Equal("Acme \"Plus\", Inc.", transactions[1].Description);
    }

    [Fact]
    public void Parse_UsesPositionalFallbackWhenHeaderIsMissing()
    {
        const string csv = """
            2026-01-01,Netflix,-149
            2026-02-01,Netflix,-149
            """;

        var transactions = Parse(csv);

        Assert.Equal(2, transactions.Count);
        Assert.Equal(new DateTime(2026, 1, 1), transactions[0].Date);
    }

    [Fact]
    public void Parse_ThrowsWhenDetectedRowsExposeFewerThanThreeColumns()
    {
        const string csv = """
            Date,Description
            2026-01-01,Netflix
            """;

        var exception = Assert.Throws<FormatException>(() => Parse(csv));

        Assert.Contains("PARSE_ERROR", exception.Message, StringComparison.Ordinal);
    }

    private IReadOnlyList<Ghostbill.Api.Models.Transaction> Parse(string csv)
    {
        var bytes = Encoding.UTF8.GetBytes(csv);
        using var stream = new MemoryStream(bytes);
        return _service.Parse(stream, "transactions.csv");
    }
}
