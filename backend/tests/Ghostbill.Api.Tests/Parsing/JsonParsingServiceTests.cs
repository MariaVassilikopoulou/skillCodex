using System.Text;
using Ghostbill.Api.Parsing.Parsers;
using Ghostbill.Api.Parsing.Shared;

namespace Ghostbill.Api.Tests.Parsing;

public sealed class JsonParsingServiceTests
{
    private readonly JsonParsingService _service = new(new ValueParsingService());

    [Fact]
    public void Parse_ParsesTopLevelArray()
    {
        const string json = """
            [
              { "date": "2026-01-01", "description": "Netflix", "amount": -149 },
              { "date": "2026-02-01", "description": "Netflix", "amount": -149 }
            ]
            """;

        var transactions = Parse(json);

        Assert.Equal(2, transactions.Count);
        Assert.Equal("Netflix", transactions[0].Description);
    }

    [Fact]
    public void Parse_ParsesTransactionsWrapperObject_CaseInsensitive()
    {
        const string json = """
            {
              "Transactions": [
                { "postedDate": "2026-01-01", "merchant": "City Utilities", "value": -399 },
                { "postedDate": "2026-02-01", "merchant": "City Utilities", "value": -420 }
              ]
            }
            """;

        var transactions = Parse(json);

        Assert.Equal(2, transactions.Count);
        Assert.Equal(-420m, transactions[1].Amount);
    }

    [Fact]
    public void Parse_ThrowsForUnsupportedRootShape()
    {
        const string json = """
            { "items": [] }
            """;

        var exception = Assert.Throws<FormatException>(() => Parse(json));

        Assert.Contains("PARSE_ERROR", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_ThrowsWhenRequiredAliasIsMissing()
    {
        const string json = """
            [
              { "date": "2026-01-01", "description": "Netflix" }
            ]
            """;

        var exception = Assert.Throws<FormatException>(() => Parse(json));

        Assert.Contains("PARSE_ERROR", exception.Message, StringComparison.Ordinal);
    }

    private IReadOnlyList<Ghostbill.Api.Models.Transaction> Parse(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        using var stream = new MemoryStream(bytes);
        return _service.Parse(stream, "transactions.json");
    }
}
