namespace Ghostbill.Api.Contracts;

public sealed class RecurringChargeOccurrence
{
    public DateTime Date { get; init; }

    public string Description { get; init; } = string.Empty;

    public decimal Amount { get; init; }
}
