using Ghostbill.Api.Contracts;
using Ghostbill.Api.Models;

namespace Ghostbill.Api.Analysis;

public interface IRecurringExpenseAnalysisService
{
    AnalysisResult Analyze(IReadOnlyList<Transaction> transactions);
}
