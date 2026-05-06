using UglyToad.PdfPig;

namespace Ghostbill.Api.Parsing.Parsers;

public interface IPdfTransactionExtractionStrategy
{
    string Name { get; }

    bool TryExtract(PdfDocument document, out IReadOnlyList<IReadOnlyList<string>> rows);
}
