using Ghostbill.Api.Analysis;
using Ghostbill.Api.Models;

namespace Ghostbill.Api.Tests.Analysis;

public sealed class RecurringExpenseAnalysisServiceTests
{
    private readonly RecurringExpenseAnalysisService _service = new();

    [Fact]
    public void Analyze_ClassifiesGhosts_AndIgnoresPositiveTransactions()
    {
        Transaction[] transactions =
        [
            TransactionAt("2024-01-25", "Salary", 35000m),
            TransactionAt("2024-01-01", "Netflix", -149m),
            TransactionAt("2024-02-01", "Netflix", -149m),
            TransactionAt("2024-03-01", "NETFLIX", -149m),
        ];

        var result = _service.Analyze(transactions);

        Assert.Equal(4, result.TotalTransactionsAnalyzed);
        Assert.Equal(3, result.OutgoingTransactionsAnalyzed);
        Assert.Single(result.Ghosts);
        Assert.Empty(result.Regulars);
        Assert.Equal("ghost", result.Ghosts[0].Classification);
        Assert.Equal("Netflix", result.Ghosts[0].Merchant);
        Assert.Equal(3, result.Ghosts[0].Occurrences);
        Assert.Equal(447m, result.Ghosts[0].TotalAmount);
        Assert.Equal(30, result.Ghosts[0].CadenceDays);
        Assert.Equal(30d, result.Ghosts[0].CadenceAverage);
    }

    [Fact]
    public void Analyze_ClassifiesRegular_WhenAmountVarianceFitsRegularThreshold()
    {
        Transaction[] transactions =
        [
            TransactionAt("2024-01-10", "City Utilities", -900m),
            TransactionAt("2024-02-10", "City Utilities", -1020m),
            TransactionAt("2024-03-10", "City Utilities", -950m),
        ];

        var result = _service.Analyze(transactions);

        Assert.Equal(3, result.OutgoingTransactionsAnalyzed);
        Assert.Empty(result.Ghosts);
        Assert.Single(result.Regulars);
        Assert.Equal("regular", result.Regulars[0].Classification);
        Assert.Equal(3, result.Regulars[0].Trend.Count);
    }

    [Fact]
    public void Analyze_SortsGhosts_ByTotalAmountThenMerchant()
    {
        Transaction[] transactions =
        [
            TransactionAt("2024-01-01", "Spotify", -100m),
            TransactionAt("2024-02-01", "Spotify", -100m),
            TransactionAt("2024-03-01", "Spotify", -100m),
            TransactionAt("2024-01-02", "Apple TV", -100m),
            TransactionAt("2024-02-02", "Apple TV", -100m),
            TransactionAt("2024-03-02", "Apple TV", -100m),
            TransactionAt("2024-01-03", "Gym", -50m),
            TransactionAt("2024-02-03", "Gym", -50m),
            TransactionAt("2024-03-03", "Gym", -50m),
        ];

        var result = _service.Analyze(transactions);

        Assert.Equal(9, result.OutgoingTransactionsAnalyzed);
        Assert.Equal(3, result.Ghosts.Count);
        Assert.Equal("Apple TV", result.Ghosts[0].Merchant);
        Assert.Equal("Spotify", result.Ghosts[1].Merchant);
        Assert.Equal("Gym", result.Ghosts[2].Merchant);
    }

    [Fact]
    public void Analyze_UsesExactCadenceAverage_AlongsideRoundedCadenceDays()
    {
        Transaction[] transactions =
        [
            TransactionAt("2024-01-01", "Service Fee", -39m),
            TransactionAt("2024-01-31", "Service Fee", -39m),
            TransactionAt("2024-03-02", "Service Fee", -39m),
        ];

        var result = _service.Analyze(transactions);

        Assert.Equal(3, result.OutgoingTransactionsAnalyzed);
        Assert.Single(result.Ghosts);
        Assert.Equal(31, result.Ghosts[0].CadenceDays);
        Assert.Equal(30.5d, result.Ghosts[0].CadenceAverage);
    }

    private static Transaction TransactionAt(string date, string description, decimal amount)
    {
        return new Transaction
        {
            Date = DateTime.Parse(date),
            Description = description,
            Amount = amount,
        };
    }
}
