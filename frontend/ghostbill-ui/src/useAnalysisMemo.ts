import { useDeferredValue, useMemo } from "react";
import type {
  AnalysisResult,
  RecurringExpenseGroup,
  Transaction,
} from "./services/api";

const NEW_GHOST_WINDOW_DAYS = 60;

export interface MerchantRowModel extends RecurringExpenseGroup {
  rank: number;
  spendShare: number;
  monthlyCost: number;
  annualCost: number;
  monthsRunning: number;
  priceDrift: number;
  isNewGhost: boolean;
  isNewThisUpload: boolean;
}

export interface TimelineTransaction extends Transaction {
  merchant: string;
  classification: string;
}

interface AnalysisMemoResult {
  ghostRows: MerchantRowModel[];
  regularRows: MerchantRowModel[];
  annualGhostCost: number;
  totalGhostSpend: number;
  totalRegularSpend: number;
  totalRecurringSpend: number;
  timelineTransactions: TimelineTransaction[];
}

function daysSince(dateValue: string) {
  const parsedDate = new Date(dateValue).getTime();
  if (Number.isNaN(parsedDate)) {
    return Number.POSITIVE_INFINITY;
  }

  return Math.floor((Date.now() - parsedDate) / (1000 * 60 * 60 * 24));
}

function decorateRows(
  groups: RecurringExpenseGroup[],
  prevGhostNames: Set<string>,
) {
  const topMerchantTotal = groups[0]?.totalAmount ?? 0;

  return groups.map((group, index) => {
    const firstTrend = group.trend[0]?.amount ?? 0;
    const lastTrend = group.trend[group.trend.length - 1]?.amount ?? 0;
    const monthlyCost = Math.round(
      group.cadenceAverage > 0
        ? group.averageAmount * ((365 / 12) / group.cadenceAverage)
        : 0,
    );
    const annualCost = Math.round(
      group.cadenceAverage > 0 ? group.averageAmount * (365 / group.cadenceAverage) : 0,
    );

    return {
      ...group,
      rank: index + 1,
      spendShare: topMerchantTotal > 0 ? group.totalAmount / topMerchantTotal : 0,
      monthlyCost,
      annualCost,
      monthsRunning: Math.max(1, Math.round((group.occurrences * group.cadenceDays) / 30)),
      priceDrift:
        group.trend.length >= 2 && firstTrend !== 0
          ? Math.round(((lastTrend - firstTrend) / firstTrend) * 100)
          : 0,
      isNewGhost:
        group.classification === "ghost" &&
        daysSince(group.firstChargeDate) <= NEW_GHOST_WINDOW_DAYS,
      isNewThisUpload:
        group.classification === "ghost" &&
        prevGhostNames.size > 0 &&
        !prevGhostNames.has(group.merchant),
    } satisfies MerchantRowModel;
  });
}

export function useAnalysisMemo(
  result: AnalysisResult | null,
  prevGhostNames: Set<string>,
): AnalysisMemoResult {
  const computedRows = useMemo(() => {
    if (!result) {
      return {
        ghostRows: [] as MerchantRowModel[],
        regularRows: [] as MerchantRowModel[],
      };
    }

    return {
      ghostRows: decorateRows(result.ghosts, prevGhostNames),
      regularRows: decorateRows(result.regulars, prevGhostNames),
    };
  }, [prevGhostNames, result]);

  const deferredGhostRows = useDeferredValue(computedRows.ghostRows);
  const deferredRegularRows = useDeferredValue(computedRows.regularRows);

  return useMemo(() => {
    const annualGhostCost = deferredGhostRows.reduce((sum, row) => sum + row.annualCost, 0);
    const totalGhostSpend = deferredGhostRows.reduce((sum, row) => sum + row.monthlyCost, 0);
    const totalRegularSpend = deferredRegularRows.reduce((sum, row) => sum + row.totalAmount, 0);
    const totalRecurringSpend =
      deferredGhostRows.reduce((sum, row) => sum + row.totalAmount, 0) + totalRegularSpend;

    const timelineTransactions = [...deferredGhostRows, ...deferredRegularRows]
      .flatMap((row) =>
        row.charges.map((charge) => ({
          ...charge,
          merchant: row.merchant,
          classification: row.classification,
        })),
      )
      .sort(
        (left, right) =>
          new Date(right.date).getTime() - new Date(left.date).getTime(),
      )
      .slice(0, 8);

    return {
      ghostRows: deferredGhostRows,
      regularRows: deferredRegularRows,
      annualGhostCost,
      totalGhostSpend,
      totalRegularSpend,
      totalRecurringSpend,
      timelineTransactions,
    };
  }, [deferredGhostRows, deferredRegularRows]);
}
