using System.Globalization;
using System.Text;
using System.Text.Json;
using Ghostbill.Api.Models;
using Ghostbill.Api.Parsing.Abstractions;
using Ghostbill.Api.Parsing.Shared;

namespace Ghostbill.Api.Parsing.Parsers;

public sealed class JsonParsingService : ITransactionFileParser
{
    private static readonly string[] DateAliases = ["date", "transactionDate", "postedDate"];
    private static readonly string[] DescriptionAliases = ["description", "text", "merchant", "name"];
    private static readonly string[] AmountAliases = ["amount", "value"];
    private readonly ValueParsingService _valueParsingService;

    static JsonParsingService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public JsonParsingService(ValueParsingService valueParsingService)
    {
        _valueParsingService = valueParsingService;
    }

    public bool CanHandle(string extension)
    {
        return string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Transaction> Parse(Stream stream, string fileName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        using var document = ReadDocument(stream);
        var root = document.RootElement;
        var transactionsElement = root.ValueKind switch
        {
            JsonValueKind.Array => root,
            JsonValueKind.Object => TryGetTransactionsArray(root),
            _ => throw new FormatException("PARSE_ERROR: Unsupported JSON root shape."),
        };

        if (transactionsElement.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException("PARSE_ERROR: Unsupported JSON root shape.");
        }

        var transactions = new List<Transaction>();
        foreach (var element in transactionsElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("PARSE_ERROR: Transaction entries must be objects.");
            }

            transactions.Add(MaterializeTransaction(element));
        }

        return transactions;
    }

    private JsonDocument ReadDocument(Stream stream)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        try
        {
            using var reader = new StreamReader(
                stream,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);
            var json = reader.ReadToEnd();
            return JsonDocument.Parse(json);
        }
        catch (DecoderFallbackException)
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            using var fallbackReader = new StreamReader(
                stream,
                Encoding.GetEncoding(1252),
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);
            var json = fallbackReader.ReadToEnd();
            return JsonDocument.Parse(json);
        }
    }

    private static JsonElement TryGetTransactionsArray(JsonElement root)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, "transactions", StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        throw new FormatException("PARSE_ERROR: Unsupported JSON root shape.");
    }

    private Transaction MaterializeTransaction(JsonElement element)
    {
        var properties = element.EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value, StringComparer.OrdinalIgnoreCase);

        var dateValue = GetRequiredPropertyValue(properties, DateAliases, "date");
        var descriptionValue = GetRequiredPropertyValue(properties, DescriptionAliases, "description");
        var amountValue = GetRequiredAmountValue(properties);

        return new Transaction
        {
            Date = _valueParsingService.ParseDate(dateValue),
            Description = descriptionValue,
            Amount = _valueParsingService.ParseAmount(amountValue),
        };
    }

    private static string GetRequiredPropertyValue(
        IReadOnlyDictionary<string, JsonElement> properties,
        IEnumerable<string> aliases,
        string logicalName)
    {
        foreach (var alias in aliases)
        {
            if (!properties.TryGetValue(alias, out var value))
            {
                continue;
            }

            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString() ?? string.Empty,
                JsonValueKind.Number => value.GetRawText(),
                _ => value.GetRawText().Trim('"'),
            };
        }

        throw new FormatException($"PARSE_ERROR: Missing required property alias for '{logicalName}'.");
    }

    private static string GetRequiredAmountValue(IReadOnlyDictionary<string, JsonElement> properties)
    {
        foreach (var alias in AmountAliases)
        {
            if (!properties.TryGetValue(alias, out var value))
            {
                continue;
            }

            return value.ValueKind switch
            {
                JsonValueKind.Number => value.GetDecimal().ToString(CultureInfo.InvariantCulture),
                JsonValueKind.String => value.GetString() ?? string.Empty,
                _ => value.GetRawText().Trim('"'),
            };
        }

        throw new FormatException("PARSE_ERROR: Missing required property alias for 'amount'.");
    }
}
