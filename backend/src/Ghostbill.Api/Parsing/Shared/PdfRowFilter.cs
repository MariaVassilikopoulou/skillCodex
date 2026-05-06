namespace Ghostbill.Api.Parsing.Shared;

public sealed class PdfRowFilter
{
    private static readonly IReadOnlySet<string> HeaderTokens =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "beskrivning",
            "referens",
            "belopp",
            "bokfortsaldo",
            "transaktionsdag",
            "bokforingsdag",
            "valutadag",
        };

    private static readonly IReadOnlySet<string> NoisePrefixes =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "saldo",
            "kontohavare",
            "privatkonto",
            "transaktioner",
            "skapad",
        };

    private static readonly IReadOnlySet<string> NoiseExact =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "sek",
        };

    public bool LooksLikeHeader(string? value)
    {
        var normalized = HeaderNormalization.Normalize(value);
        return HeaderTokens.Contains(normalized);
    }

    public bool LooksLikeNoise(string? value)
    {
        var normalized = HeaderNormalization.Normalize(value);
        return NoiseExact.Contains(normalized) || NoisePrefixes.Any(normalized.StartsWith);
    }
}
