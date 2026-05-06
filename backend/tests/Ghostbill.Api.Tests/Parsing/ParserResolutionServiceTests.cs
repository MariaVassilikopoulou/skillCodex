using Ghostbill.Api.Contracts;
using Ghostbill.Api.Models;
using Ghostbill.Api.Parsing.Abstractions;
using Ghostbill.Api.Parsing.Resolution;

namespace Ghostbill.Api.Tests.Parsing;

public sealed class ParserResolutionServiceTests
{
    [Fact]
    public void Resolve_ReturnsMatchingParser_ForKnownExtension()
    {
        var parser = new FakeParser(".csv");
        var service = new ParserResolutionService([parser]);

        var resolved = service.Resolve("transactions.CSV");

        Assert.Same(parser, resolved);
    }

    [Fact]
    public void Resolve_ThrowsUnsupportedFormat_WhenNoParserMatches()
    {
        var service = new ParserResolutionService([new FakeParser(".csv")]);

        var exception = Assert.Throws<GhostbillRequestException>(() => service.Resolve("transactions.txt"));

        Assert.Equal(ErrorCodes.UnsupportedFormat, exception.Code);
    }

    [Fact]
    public void Constructor_Throws_WhenMultipleParsersHandleSameKnownExtension()
    {
        var first = new FakeParser(".json");
        var second = new FakeParser(".json");

        var exception = Assert.Throws<InvalidOperationException>(() => new ParserResolutionService([first, second]));

        Assert.Contains(".json", exception.Message, StringComparison.Ordinal);
    }

    private sealed class FakeParser : ITransactionFileParser
    {
        private readonly string _extension;

        public FakeParser(string extension)
        {
            _extension = extension;
        }

        public bool CanHandle(string extension)
        {
            return string.Equals(_extension, extension, StringComparison.OrdinalIgnoreCase);
        }

        public IReadOnlyList<Transaction> Parse(Stream stream, string fileName)
        {
            return [];
        }
    }
}
