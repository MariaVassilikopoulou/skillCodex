export interface Transaction {
  date: string;
  description: string;
  amount: number;
}

export interface AnalysisSummary {
  label: string;
  amount: number;
}

export interface RecurringExpenseGroup {
  merchant: string;
  classification: string;
  totalAmount: number;
  averageAmount: number;
  occurrences: number;
  cadenceDays: number;
  cadenceAverage: number;
  firstChargeDate: string;
  lastChargeDate: string;
  charges: Transaction[];
  trend: AnalysisSummary[];
}

export interface AnalysisResult {
  ghosts: RecurringExpenseGroup[];
  regulars: RecurringExpenseGroup[];
  totalTransactionsAnalyzed: number;
  outgoingTransactionsAnalyzed: number;
  totalRecurringCharges: number;
}

export interface ApiError extends Error {
  code: string;
  details?: string;
  status: number;
}

interface ErrorResponse {
  message?: string;
  code?: string;
  details?: string;
}

const DEFAULT_API_BASE_URL = "http://localhost:5172";

function getApiBaseUrl() {
  return (import.meta.env.VITE_API_BASE_URL ?? DEFAULT_API_BASE_URL).replace(/\/$/, "");
}

function createApiError(
  message: string,
  code: string,
  status: number,
  details?: string,
): ApiError {
  const error = new Error(message) as ApiError;
  error.code = code;
  error.status = status;
  error.details = details;
  return error;
}

export async function analyzeTransactions(
  file: File,
  signal?: AbortSignal,
): Promise<AnalysisResult> {
  const formData = new FormData();
  formData.append("file", file);

  const response = await fetch(`${getApiBaseUrl()}/api/transactions/analyze`, {
    method: "POST",
    body: formData,
    signal,
  });

  if (!response.ok) {
    let payload: ErrorResponse | null = null;

    try {
      payload = (await response.json()) as ErrorResponse;
    } catch {
      payload = null;
    }

    throw createApiError(
      payload?.message ?? "The transaction file could not be analyzed.",
      payload?.code ?? "UNKNOWN_ERROR",
      response.status,
      payload?.details,
    );
  }

  return (await response.json()) as AnalysisResult;
}
