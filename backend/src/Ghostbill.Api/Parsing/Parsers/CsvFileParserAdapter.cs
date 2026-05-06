using Ghostbill.Api.Models;
using Ghostbill.Api.Parsing.Abstractions;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed class CsvFileParserAdapter : ITransactionFileParser
{
    private readonly CsvParsingService _csvParsingService;

    public CsvFileParserAdapter(CsvParsingService csvParsingService)
    {
        _csvParsingService = csvParsingService;
    }

    public bool CanHandle(string extension)
    {
        return string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Transaction> Parse(Stream stream, string fileName)
    {
        return _csvParsingService.Parse(stream, fileName);
    }
}
