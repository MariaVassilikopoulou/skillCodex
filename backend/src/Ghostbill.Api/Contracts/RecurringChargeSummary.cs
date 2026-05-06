namespace Ghostbill.Api.Contracts;

public sealed class RecurringChargeSummary
{
    public string Merchant { get; init; } = string.Empty;

    public string Classification { get; init; } = string.Empty;

    public decimal TotalAmount { get; init; }

    public decimal AverageAmount { get; init; }

    public int Occurrences { get; init; }

    public int CadenceDays { get; init; }

    public double CadenceAverage { get; init; }

    public DateTime FirstChargeDate { get; init; }

    public DateTime LastChargeDate { get; init; }

    public IReadOnlyList<RecurringChargeOccurrence> Charges { get; init; } = [];

    public IReadOnlyList<TrendPoint> Trend { get; init; } = [];
}
