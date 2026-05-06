import { startTransition, useMemo, useRef, useState } from "react";
import {
  analyzeTransactions,
  type AnalysisResult,
  type ApiError,
} from "./services/api";

type SupportedFormat = "csv" | "xlsx" | "json" | "pdf";
type UploadStatus = "idle" | "selected" | "uploading" | "success" | "error";

export interface FilePreview {
  name: string;
  size: number;
  detectedFormat: Uppercase<SupportedFormat>;
  estimatedRows?: number;
}

export interface FileState {
  selectedFile: File | null;
  preview: FilePreview | null;
  uploadStatus: UploadStatus;
}

export interface AnalysisState {
  loading: boolean;
  result: AnalysisResult | null;
  error: ApiError | null;
}

export interface RequestState {
  requestId: number;
  controller: AbortController | null;
}

interface UseFileUploadOptions {
  devMode: boolean;
  devResult: AnalysisResult;
}

const SUPPORTED_EXTENSIONS: Record<SupportedFormat, string[]> = {
  csv: [".csv"],
  xlsx: [".xlsx"],
  json: [".json"],
  pdf: [".pdf"],
};

const MIME_LOOKUP: Record<SupportedFormat, string[]> = {
  csv: ["text/csv", "application/csv"],
  xlsx: [
    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
  ],
  json: ["application/json", "text/json"],
  pdf: ["application/pdf"],
};

function createClientError(message: string, code: string, details?: string) {
  const error = new Error(message) as ApiError;
  error.code = code;
  error.details = details;
  error.status = 400;
  return error;
}

function detectFormat(file: File): SupportedFormat | null {
  const normalizedName = file.name.toLowerCase();
  const normalizedType = file.type.toLowerCase();

  for (const [format, extensions] of Object.entries(SUPPORTED_EXTENSIONS) as [
    SupportedFormat,
    string[],
  ][]) {
    if (extensions.some((extension) => normalizedName.endsWith(extension))) {
      return format;
    }

    if (normalizedType && MIME_LOOKUP[format].includes(normalizedType)) {
      return format;
    }
  }

  return null;
}

async function estimateRows(file: File, format: SupportedFormat) {
  if (format === "xlsx" || format === "pdf") {
    return undefined;
  }

  try {
    const content = await file.text();

    if (format === "csv") {
      const nonEmptyLines = content
        .split(/\r?\n/)
        .map((line) => line.trim())
        .filter(Boolean);

      if (nonEmptyLines.length === 0) {
        return 0;
      }

      return Math.max(nonEmptyLines.length - 1, 0);
    }

    const parsed = JSON.parse(content) as unknown;
    if (Array.isArray(parsed)) {
      return parsed.length;
    }

    if (
      parsed &&
      typeof parsed === "object" &&
      "transactions" in parsed &&
      Array.isArray((parsed as { transactions?: unknown }).transactions)
    ) {
      return (parsed as { transactions: unknown[] }).transactions.length;
    }
  } catch {
    return undefined;
  }

  return undefined;
}

function createPreview(file: File, format: SupportedFormat, estimatedRows?: number): FilePreview {
  return {
    name: file.name,
    size: file.size,
    detectedFormat: format.toUpperCase() as Uppercase<SupportedFormat>,
    estimatedRows,
  };
}

export function useFileUpload({ devMode, devResult }: UseFileUploadOptions) {
  const [fileState, setFileState] = useState<FileState>({
    selectedFile: null,
    preview: null,
    uploadStatus: "idle",
  });
  const [analysisState, setAnalysisState] = useState<AnalysisState>({
    loading: false,
    result: null,
    error: null,
  });
  const [requestState, setRequestState] = useState<RequestState>({
    requestId: 0,
    controller: null,
  });

  const requestIdRef = useRef(0);
  const controllerRef = useRef<AbortController | null>(null);

  const resetFile = useMemo(
    () => () => {
      controllerRef.current?.abort();
      controllerRef.current = null;
      setRequestState((current) => ({ ...current, controller: null }));
      setFileState({
        selectedFile: null,
        preview: null,
        uploadStatus: "idle",
      });
      setAnalysisState((current) => ({
        ...current,
        loading: false,
        error: null,
      }));
    },
    [],
  );

  const resetAll = useMemo(
    () => () => {
      controllerRef.current?.abort();
      controllerRef.current = null;
      setRequestState((current) => ({ ...current, controller: null }));
      setFileState({
        selectedFile: null,
        preview: null,
        uploadStatus: "idle",
      });
      setAnalysisState({
        loading: false,
        result: null,
        error: null,
      });
    },
    [],
  );

  const dismissError = useMemo(
    () => () => {
      setAnalysisState((current) => ({ ...current, error: null }));
    },
    [],
  );

  const selectFile = useMemo(
    () =>
      async (nextFile: File | null) => {
        if (!nextFile) {
          return;
        }

        const format = detectFormat(nextFile);
        if (!format) {
          setAnalysisState((current) => ({
            ...current,
            error: createClientError(
              "That file format isn't supported.",
              "UNSUPPORTED_FORMAT",
              "Supported formats: CSV, XLSX, JSON, PDF.",
            ),
          }));
          return;
        }

        if (nextFile.size === 0) {
          setAnalysisState((current) => ({
            ...current,
            error: createClientError(
              "Choose a non-empty transaction file.",
              "INVALID_FILE",
            ),
          }));
          return;
        }

        controllerRef.current?.abort();

        const estimatedRows = await estimateRows(nextFile, format);
        const preview = createPreview(nextFile, format, estimatedRows);
        const controller = new AbortController();
        const nextRequestId = requestIdRef.current + 1;
        requestIdRef.current = nextRequestId;
        controllerRef.current = controller;

        setRequestState({
          requestId: nextRequestId,
          controller,
        });
        setFileState({
          selectedFile: nextFile,
          preview,
          uploadStatus: "uploading",
        });
        setAnalysisState((current) => ({
          ...current,
          loading: true,
          error: null,
        }));

        try {
          const result = devMode
            ? await new Promise<AnalysisResult>((resolve) => {
                window.setTimeout(() => resolve(devResult), 240);
              })
            : await analyzeTransactions(nextFile, controller.signal);

          if (requestIdRef.current !== nextRequestId) {
            return;
          }

          startTransition(() => {
            setAnalysisState({
              loading: false,
              result,
              error: null,
            });
            setFileState({
              selectedFile: nextFile,
              preview,
              uploadStatus: "success",
            });
            setRequestState({
              requestId: nextRequestId,
              controller: null,
            });
          });
        } catch (error) {
          if (controller.signal.aborted || requestIdRef.current !== nextRequestId) {
            return;
          }

          const apiError =
            error instanceof Error && "code" in error
              ? (error as ApiError)
              : createClientError(
                  "The transaction file could not be analyzed.",
                  "UNKNOWN_ERROR",
                );

          setAnalysisState((current) => ({
            ...current,
            loading: false,
            error: apiError,
          }));
          setFileState({
            selectedFile: nextFile,
            preview,
            uploadStatus: "error",
          });
          setRequestState({
            requestId: nextRequestId,
            controller: null,
          });
        }
      },
    [devMode, devResult],
  );

  return {
    fileState,
    analysisState,
    requestState,
    selectFile,
    resetFile,
    resetAll,
    dismissError,
  };
}
