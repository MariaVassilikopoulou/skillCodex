using Ghostbill.Api.Contracts;
using Ghostbill.Api.Parsing.Abstractions;

namespace Ghostbill.Api.Parsing.Resolution;

public sealed class ParserResolutionService
{
    private static readonly string[] KnownExtensions = [".csv", ".xlsx", ".json", ".pdf"];
    private readonly IReadOnlyList<ITransactionFileParser> _parsers;

    public ParserResolutionService(IEnumerable<ITransactionFileParser> parsers)
    {
        _parsers = parsers
            .OrderBy(static parser => parser.GetType().FullName, StringComparer.Ordinal)
            .ToArray();

        ValidateParserConfiguration();
    }

    public ITransactionFileParser Resolve(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new GhostbillRequestException(
                ErrorCodes.InvalidFile,
                "The uploaded file must include a file name.");
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            throw new GhostbillRequestException(
                ErrorCodes.UnsupportedFormat,
                "The uploaded file extension is not supported.",
                "No file extension was supplied.");
        }

        var matches = _parsers
            .Where(parser => parser.CanHandle(extension))
            .ToArray();

        return matches.Length switch
        {
            0 => throw new GhostbillRequestException(
                ErrorCodes.UnsupportedFormat,
                "The uploaded file extension is not supported.",
                $"No parser is registered for extension '{extension}'."),
            1 => matches[0],
            _ => throw new InvalidOperationException(
                $"Multiple parsers were registered for extension '{extension}'.")
        };
    }

    private void ValidateParserConfiguration()
    {
        foreach (var extension in KnownExtensions)
        {
            var matches = _parsers.Count(parser => parser.CanHandle(extension));
            if (matches > 1)
            {
                throw new InvalidOperationException(
                    $"Multiple parsers were registered for extension '{extension}'.");
            }
        }
    }
}
