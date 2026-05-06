namespace Ghostbill.Api.Contracts;

public sealed class AnalysisResult
{
    public IReadOnlyList<RecurringChargeSummary> Ghosts { get; init; } = [];

    public IReadOnlyList<RecurringChargeSummary> Regulars { get; init; } = [];

    public int TotalTransactionsAnalyzed { get; init; }

    public int OutgoingTransactionsAnalyzed { get; init; }

    public int TotalRecurringCharges { get; init; }
}
