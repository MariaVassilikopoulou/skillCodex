namespace Ghostbill.Api.Parsing.Shared;

public static class ParsingAliases
{
    public static readonly IReadOnlySet<string> Date =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "transaktionsdag",
            "transactiondate",
            "bokforingsdag",
            "posteddate",
            "date",
            "valutadag",
            "valuedate",
        };

    public static readonly IReadOnlySet<string> Description =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "beskrivning",
            "description",
            "text",
            "merchant",
            "name",
            "referens",
            "reference",
        };

    public static readonly IReadOnlySet<string> Amount =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "belopp",
            "amount",
            "value",
        };
}
