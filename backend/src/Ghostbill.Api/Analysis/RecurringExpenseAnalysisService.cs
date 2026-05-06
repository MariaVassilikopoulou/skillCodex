using System.Globalization;
using System.Text.RegularExpressions;
using Ghostbill.Api.Contracts;
using Ghostbill.Api.Models;

namespace Ghostbill.Api.Analysis;

public sealed partial class RecurringExpenseAnalysisService : IRecurringExpenseAnalysisService
{
    private const string GhostClassification = "ghost";
    private const string RegularClassification = "regular";

    public AnalysisResult Analyze(IReadOnlyList<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        var outgoingTransactions = transactions
            .Where(static transaction => transaction.Amount < 0)
            .ToArray();

        var recurringCharges = outgoingTransactions
            .GroupBy(transaction => NormalizeMerchant(transaction.Description), StringComparer.Ordinal)
            .Select(BuildRecurringChargeSummary)
            .Where(static summary => summary is not null)
            .Cast<RecurringChargeSummary>()
            .ToArray();

        var ghosts = recurringCharges
            .Where(static summary => summary.Classification == GhostClassification)
            .OrderByDescending(static summary => summary.TotalAmount)
            .ThenBy(static summary => summary.Merchant, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var regulars = recurringCharges
            .Where(static summary => summary.Classification == RegularClassification)
            .OrderByDescending(static summary => summary.TotalAmount)
            .ThenBy(static summary => summary.Merchant, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new AnalysisResult
        {
            Ghosts = ghosts,
            Regulars = regulars,
            TotalTransactionsAnalyzed = transactions.Count,
            OutgoingTransactionsAnalyzed = outgoingTransactions.Length,
            TotalRecurringCharges = ghosts.Length + regulars.Length,
        };
    }

    private static RecurringChargeSummary? BuildRecurringChargeSummary(IGrouping<string, Transaction> group)
    {
        var orderedTransactions = group
            .OrderBy(static transaction => transaction.Date)
            .ThenBy(static transaction => transaction.Description, StringComparer.Ordinal)
            .ThenBy(static transaction => transaction.Amount)
            .ToArray();

        if (orderedTransactions.Length < 2)
        {
            return null;
        }

        var intervals = orderedTransactions
            .Zip(orderedTransactions.Skip(1), static (previous, current) => (current.Date - previous.Date).TotalDays)
            .ToArray();

        if (intervals.Length == 0)
        {
            return null;
        }

        var cadenceAverage = intervals.Average();
        if (cadenceAverage < 7 || cadenceAverage > 40)
        {
            return null;
        }

        var absoluteAmounts = orderedTransactions
            .Select(static transaction => decimal.Abs(transaction.Amount))
            .ToArray();

        var meanAmount = absoluteAmounts.Average();
        if (meanAmount == 0)
        {
            return null;
        }

        var amountVariance = (absoluteAmounts.Max() - absoluteAmounts.Min()) / meanAmount;
        var intervalVariance = intervals.Max() - intervals.Min();
        var classification = Classify(orderedTransactions.Length, amountVariance, intervalVariance);
        if (classification is null)
        {
            return null;
        }

        return new RecurringChargeSummary
        {
            Merchant = SelectDisplayName(orderedTransactions),
            Classification = classification,
            TotalAmount = absoluteAmounts.Sum(),
            AverageAmount = Math.Round(meanAmount, 2, MidpointRounding.AwayFromZero),
            Occurrences = orderedTransactions.Length,
            CadenceDays = (int)Math.Round(cadenceAverage, MidpointRounding.AwayFromZero),
            CadenceAverage = cadenceAverage,
            FirstChargeDate = orderedTransactions[0].Date,
            LastChargeDate = orderedTransactions[^1].Date,
            Charges = orderedTransactions
                .OrderByDescending(static transaction => transaction.Date)
                .ThenBy(static transaction => transaction.Description, StringComparer.Ordinal)
                .Select(static transaction => new RecurringChargeOccurrence
                {
                    Date = transaction.Date,
                    Description = transaction.Description,
                    Amount = decimal.Abs(transaction.Amount),
                })
                .ToArray(),
            Trend = BuildTrend(orderedTransactions),
        };
    }

    private static IReadOnlyList<TrendPoint> BuildTrend(IEnumerable<Transaction> transactions)
    {
        return transactions
            .GroupBy(
                static transaction => transaction.Date.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                StringComparer.Ordinal)
            .OrderBy(static group => group.Key, StringComparer.Ordinal)
            .Select(static group => new TrendPoint
            {
                Label = group.Key,
                Amount = group.Sum(static transaction => decimal.Abs(transaction.Amount)),
            })
            .ToArray();
    }

    private static string SelectDisplayName(IEnumerable<Transaction> transactions)
    {
        return transactions
            .GroupBy(
                static transaction => transaction.Description ?? string.Empty,
                StringComparer.Ordinal)
            .Select(static group => new
            {
                Description = group.Key,
                Count = group.Count(),
                EarliestDate = group.Min(static transaction => transaction.Date),
            })
            .OrderByDescending(static candidate => candidate.Count)
            .ThenBy(static candidate => candidate.EarliestDate)
            .ThenBy(static candidate => candidate.Description, StringComparer.Ordinal)
            .Select(static candidate => candidate.Description)
            .FirstOrDefault() ?? string.Empty;
    }

    private static string NormalizeMerchant(string description)
    {
        var upperInvariant = (description ?? string.Empty).ToUpperInvariant();
        var lettersOnly = NonLettersRegex().Replace(upperInvariant, " ");
        return WhitespaceRegex().Replace(lettersOnly, " ").Trim();
    }

    private static string? Classify(int occurrences, decimal amountVariance, double intervalVariance)
    {
        if (occurrences >= 3 && amountVariance <= 0.03m && intervalVariance <= 5)
        {
            return GhostClassification;
        }

        if (amountVariance <= 0.35m && intervalVariance <= 12)
        {
            return RegularClassification;
        }

        return null;
    }

    [GeneratedRegex("[^A-ZÅÄÖ ]", RegexOptions.CultureInvariant)]
    private static partial Regex NonLettersRegex();

    [GeneratedRegex("\\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();
}
