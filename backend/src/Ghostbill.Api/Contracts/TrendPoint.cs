namespace Ghostbill.Api.Contracts;

public sealed class TrendPoint
{
    public string Label { get; init; } = string.Empty;

    public decimal Amount { get; init; }
}
