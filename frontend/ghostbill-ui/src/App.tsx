import {
  memo,
  useEffect,
  useMemo,
  useRef,
  useState,
  type CSSProperties,
  type DragEvent,
} from "react";
import "./App.css";
import type { AnalysisResult, ApiError } from "./services/api";
import { useAnalysisMemo, type MerchantRowModel } from "./useAnalysisMemo";
import { useDismissed } from "./useDismissed";
import { useFileUpload } from "./useFileUpload";
import { usePrevGhosts } from "./usePrevGhosts";

const currencyFormatter = new Intl.NumberFormat("sv-SE", {
  style: "currency",
  currency: "SEK",
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

const timelineDateFormatter = new Intl.DateTimeFormat("en-US", {
  month: "short",
  day: "numeric",
});

const formatChips = ["CSV", "XLSX", "JSON", "PDF"] as const;

function formatCurrency(value: number) {
  return currencyFormatter.format(value);
}

function formatFileSize(size: number) {
  if (size < 1024) {
    return `${size} B`;
  }

  if (size < 1024 * 1024) {
    return `${(size / 1024).toFixed(1)} KB`;
  }

  return `${(size / (1024 * 1024)).toFixed(1)} MB`;
}

function buildDevResult(): AnalysisResult {
  return {
    ghosts: [
      {
        merchant: "Netflix",
        classification: "ghost",
        totalAmount: 894,
        averageAmount: 149,
        occurrences: 6,
        cadenceDays: 30,
        cadenceAverage: 30.2,
        firstChargeDate: "2026-01-03T00:00:00.000Z",
        lastChargeDate: "2026-06-03T00:00:00.000Z",
        charges: [
          { date: "2026-06-03T00:00:00.000Z", description: "Netflix", amount: 149 },
          { date: "2026-05-04T00:00:00.000Z", description: "Netflix", amount: 149 },
          { date: "2026-04-04T00:00:00.000Z", description: "Netflix", amount: 149 },
          { date: "2026-03-05T00:00:00.000Z", description: "Netflix", amount: 149 },
          { date: "2026-02-03T00:00:00.000Z", description: "Netflix", amount: 149 },
          { date: "2026-01-03T00:00:00.000Z", description: "Netflix", amount: 149 },
        ],
        trend: [
          { label: "2026-01", amount: 149 },
          { label: "2026-02", amount: 149 },
          { label: "2026-03", amount: 149 },
          { label: "2026-04", amount: 149 },
          { label: "2026-05", amount: 149 },
          { label: "2026-06", amount: 149 },
        ],
      },
    ],
    regulars: [
      {
        merchant: "City Utilities",
        classification: "regular",
        totalAmount: 2200,
        averageAmount: 367,
        occurrences: 6,
        cadenceDays: 31,
        cadenceAverage: 30.4,
        firstChargeDate: "2026-01-11T00:00:00.000Z",
        lastChargeDate: "2026-06-11T00:00:00.000Z",
        charges: [
          { date: "2026-06-11T00:00:00.000Z", description: "City Utilities", amount: 410 },
          { date: "2026-05-11T00:00:00.000Z", description: "City Utilities", amount: 360 },
          { date: "2026-04-10T00:00:00.000Z", description: "City Utilities", amount: 325 },
          { date: "2026-03-10T00:00:00.000Z", description: "City Utilities", amount: 300 },
          { date: "2026-02-07T00:00:00.000Z", description: "City Utilities", amount: 355 },
          { date: "2026-01-11T00:00:00.000Z", description: "City Utilities", amount: 450 },
        ],
        trend: [
          { label: "2026-01", amount: 450 },
          { label: "2026-02", amount: 355 },
          { label: "2026-03", amount: 300 },
          { label: "2026-04", amount: 325 },
          { label: "2026-05", amount: 360 },
          { label: "2026-06", amount: 410 },
        ],
      },
    ],
    totalTransactionsAnalyzed: 24,
    outgoingTransactionsAnalyzed: 12,
    totalRecurringCharges: 2,
  };
}

function GhostIcon({ size }: { size: number }) {
  return (
    <svg
      aria-hidden="true"
      className="ghost-icon"
      height={size}
      viewBox="0 0 64 64"
      width={size}
    >
      <path
        d="M32 6c-12.2 0-22 9.8-22 22v30.3c0 1.4 1.6 2.2 2.8 1.4L21 54l7.2 5.3c1 .8 2.5.8 3.6 0L39 54l7.2 5.3c1.2.8 2.8 0 2.8-1.4V28C49 15.8 44.2 6 32 6Z"
        fill="currentColor"
      />
      <ellipse cx="24" cy="29" fill="#fff" rx="4.5" ry="6.5" />
      <ellipse cx="40" cy="29" fill="#fff" rx="4.5" ry="6.5" />
    </svg>
  );
}

function formatCadenceLabel(value: number) {
  return value.toFixed(1).replace(".", ",");
}

const MerchantRow = memo(function MerchantRow({
  row,
  isDismissed,
  onDismiss,
}: {
  row: MerchantRowModel;
  isDismissed: boolean;
  onDismiss: (merchant: string) => void;
}) {
  const animationStyle = {
    animationDelay: `${row.rank * 70}ms`,
  } satisfies CSSProperties;

  return (
    <article className="merchant-row" style={animationStyle}>
      <div className="merchant-row__main">
        <div className="merchant-row__badges">
          <span
            className={`merchant-badge merchant-badge--${row.classification}`}
          >
            {row.classification === "ghost" ? <GhostIcon size={12} /> : null}
            {row.classification === "ghost" ? "Ghost" : "Regular"}
          </span>
          {row.isNewThisUpload ? (
            <span className="merchant-badge merchant-badge--new-scan">
              New this scan
            </span>
          ) : null}
          {row.isNewGhost && !row.isNewThisUpload ? (
            <span className="merchant-badge merchant-badge--new-trial">
              New · may be a trial
            </span>
          ) : null}
        </div>
        <h3 className="merchant-row__name">{row.merchant}</h3>
        <p className="merchant-row__detail">
          Every ~{row.cadenceDays} days · {row.occurrences} charges · ~
          {row.monthsRunning} months
        </p>
      </div>

      <div className="merchant-row__metrics">
        <div className="merchant-row__paid">
          <span className="metric-label">already paid</span>
          <strong>{formatCurrency(row.totalAmount)}</strong>
          <span>{formatCurrency(row.averageAmount)} per charge</span>
        </div>

        {row.classification === "ghost" ? (
          <>
            <strong className="merchant-row__annual">
              ~{formatCurrency(row.annualCost)}/yr
            </strong>
            <span className="merchant-row__helper">
              Based on {formatCadenceLabel(row.cadenceAverage)}-day billing rhythm
            </span>
            <button
              className="merchant-row__dismiss"
              disabled={isDismissed}
              onClick={() => onDismiss(row.merchant)}
              type="button"
            >
              I know about this
            </button>
          </>
        ) : null}
      </div>
    </article>
  );
});

function StatCard({
  label,
  value,
  subtext,
  accent,
  helper,
}: {
  label: string;
  value: string;
  subtext: string;
  accent?: string;
  helper?: string;
}) {
  return (
    <article className="stat-card">
      <span className="stat-card__label">{label}</span>
      <strong className="stat-card__value">{value}</strong>
      <span className="stat-card__subtext">{subtext}</span>
      {accent ? <span className="stat-card__accent">{accent}</span> : null}
      {helper ? <span className="stat-card__helper">{helper}</span> : null}
    </article>
  );
}

function SkeletonResults() {
  return (
    <section aria-live="polite" className="results-shell">
      <div className="summary-grid summary-grid--loading">
        {Array.from({ length: 3 }).map((_, index) => (
          <div className="stat-card stat-card--skeleton" key={index} />
        ))}
      </div>
      <div className="panel panel--skeleton" />
      <div className="panel panel--skeleton" />
    </section>
  );
}

function getErrorCopy(error: ApiError) {
  switch (error.code) {
    case "INVALID_FILE":
      return "Choose a non-empty CSV, XLSX, JSON, or PDF file.";
    case "UNSUPPORTED_FORMAT":
      return "That file format isn't supported. Upload CSV, XLSX, JSON, or PDF.";
    case "PARSE_ERROR":
      return error.details ? `${error.message} ${error.details}` : error.message;
    case "NO_DATA_FOUND":
      return "No transaction rows were found in the uploaded file.";
    default:
      return error.message;
  }
}

function buildExportCsv(rows: MerchantRowModel[]) {
  const header = [
    "Merchant",
    "Per charge (SEK)",
    "Times charged",
    "Already paid (SEK)",
    "Est. annual (SEK)",
  ];

  const lines = rows.map((row) =>
    [
      row.merchant,
      row.averageAmount.toFixed(2),
      row.occurrences,
      row.totalAmount.toFixed(2),
      row.annualCost.toFixed(2),
    ]
      .map((value) => `"${String(value).replace(/"/g, "\"\"")}"`)
      .join(","),
  );

  return [header.join(","), ...lines].join("\n");
}

export default function App() {
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [dragDepth, setDragDepth] = useState(0);
  const devMode = useMemo(
    () => new URLSearchParams(window.location.search).get("dev") === "1",
    [],
  );
  const devResult = useMemo(() => buildDevResult(), []);

  const { dismissedNames, dismissMerchant, restoreMerchant } = useDismissed();
  const { prevGhostNames, saveGhostNames } = usePrevGhosts();
  const {
    fileState,
    analysisState,
    selectFile,
    resetAll,
    resetFile,
    dismissError,
  } = useFileUpload({
    devMode,
    devResult,
  });
  const analysisMemo = useAnalysisMemo(analysisState.result, prevGhostNames);

  const activeGhostRows = useMemo(
    () =>
      analysisMemo.ghostRows.filter(
        (row) => !dismissedNames.has(row.merchant),
      ),
    [analysisMemo.ghostRows, dismissedNames],
  );
  const dismissedGhostRows = useMemo(
    () =>
      analysisMemo.ghostRows.filter((row) => dismissedNames.has(row.merchant)),
    [analysisMemo.ghostRows, dismissedNames],
  );

  useEffect(() => {
    if (!analysisState.result) {
      return;
    }

    saveGhostNames(analysisMemo.ghostRows.map((row) => row.merchant));
  }, [analysisMemo.ghostRows, analysisState.result, saveGhostNames]);

  const onFileChange = async (files: FileList | null) => {
    await selectFile(files?.[0] ?? null);
  };

  const handleDragEnter = (event: DragEvent<HTMLLabelElement>) => {
    event.preventDefault();
    event.stopPropagation();
    setDragDepth((current) => current + 1);
  };

  const handleDragLeave = (event: DragEvent<HTMLLabelElement>) => {
    event.preventDefault();
    event.stopPropagation();
    setDragDepth((current) => Math.max(current - 1, 0));
  };

  const handleDragOver = (event: DragEvent<HTMLLabelElement>) => {
    event.preventDefault();
    event.stopPropagation();
  };

  const handleDrop = async (event: DragEvent<HTMLLabelElement>) => {
    event.preventDefault();
    event.stopPropagation();
    setDragDepth(0);
    await onFileChange(event.dataTransfer.files);
  };

  const handleDownload = () => {
    const csvContent = buildExportCsv(activeGhostRows);
    const blob = new Blob([csvContent], { type: "text/csv" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = "ghostbill-ghosts.csv";
    anchor.click();
    URL.revokeObjectURL(url);
  };

  const isIdle = dragDepth === 0 && !analysisState.loading;

  return (
    <main className="app-shell">
      <div className="app-backdrop" />
      <section className="hero">
        <div className="hero__copy">
          <span className="hero__eyebrow">Ghostbill</span>
          <h1>Spot the charges that quietly keep billing you.</h1>
          <p>
            Upload a bank file to separate likely forgotten subscriptions from
            the bills that keep coming that you actually expect.
          </p>
          <div className="format-chips">
            {formatChips.map((chip) => (
              <span className="format-chip" key={chip}>
                {chip}
              </span>
            ))}
          </div>
        </div>

        <section className="upload-panel">
          <label
            className={[
              "upload-zone",
              dragDepth > 0 ? "upload-zone--active" : "",
              isIdle ? "upload-zone--idle" : "",
            ]
              .filter(Boolean)
              .join(" ")}
            onDragEnter={handleDragEnter}
            onDragLeave={handleDragLeave}
            onDragOver={handleDragOver}
            onDrop={handleDrop}
          >
            <input
              accept=".csv,.xlsx,.json,.pdf"
              className="sr-only"
              onChange={(event) => {
                void onFileChange(event.target.files);
                event.currentTarget.value = "";
              }}
              ref={fileInputRef}
              type="file"
            />

            <div className="upload-zone__content">
              <GhostIcon size={28} />
              <strong>Drop a bank file here</strong>
              <p>CSV, XLSX, JSON, or text-based PDF</p>
              <button
                className="upload-zone__button"
                onClick={(event) => {
                  event.preventDefault();
                  fileInputRef.current?.click();
                }}
                type="button"
              >
                Choose file
              </button>
            </div>
          </label>

          <div className="upload-controls">
            <button className="text-button" onClick={resetFile} type="button">
              Reset file
            </button>
            <button className="text-button" onClick={resetAll} type="button">
              Reset all
            </button>
          </div>

          {fileState.preview ? (
            <div className="file-preview">
              <div>
                <strong>{fileState.preview.name}</strong>
                <p>
                  {formatFileSize(fileState.preview.size)} ·{" "}
                  {fileState.preview.detectedFormat}
                  {typeof fileState.preview.estimatedRows === "number"
                    ? ` · ~${fileState.preview.estimatedRows} rows`
                    : ""}
                </p>
              </div>
              <span className="status-pill">
                {analysisState.loading
                  ? "Analyzing"
                  : fileState.uploadStatus === "success"
                    ? "Ready"
                    : fileState.uploadStatus === "error"
                      ? "Needs attention"
                      : "Selected"}
              </span>
            </div>
          ) : null}
        </section>
      </section>

      <div aria-live="assertive" className="toast-region">
        {analysisState.error ? (
          <aside className="toast">
            <div>
              <strong>Upload issue</strong>
              <p>{getErrorCopy(analysisState.error)}</p>
            </div>
            <button onClick={dismissError} type="button">
              Dismiss
            </button>
          </aside>
        ) : null}
      </div>

      {analysisState.loading ? <SkeletonResults /> : null}

      {!analysisState.loading && analysisState.result ? (
        <section aria-live="polite" className="results-shell">
          <header className="results-shell__header">
            <div>
              <span className="panel-kicker">Scan results</span>
              <h2>Recurring charges found</h2>
            </div>
            {devMode ? <span className="dev-pill">Dev</span> : null}
          </header>

          <div className="summary-grid">
            <StatCard
              accent={
                analysisMemo.annualGhostCost > 0
                  ? `~${formatCurrency(analysisMemo.annualGhostCost)}/year`
                  : undefined
              }
              label="Likely forgotten"
              subtext="Estimated monthly ghost cost"
              helper="Based on the observed billing rhythm in your file."
              value={formatCurrency(analysisMemo.totalGhostSpend)}
            />
            <StatCard
              label="Found in your file"
              subtext="Total across all repeat charges in this file"
              value={formatCurrency(analysisMemo.totalRecurringSpend)}
            />
            <StatCard
              label="Transactions checked"
              subtext={`${analysisState.result.totalRecurringCharges} repeat patterns identified`}
              value={String(analysisState.result.outgoingTransactionsAnalyzed)}
            />
          </div>

          <section className="panel panel--ghosts">
            <div className="panel__header">
              <div>
                <span className="panel-kicker">
                  <GhostIcon size={14} /> Ghosts
                </span>
                <h2>Charges you may have forgotten about</h2>
                <p>Same amount. Same timing. Do you still need these?</p>
              </div>

              <div className="panel__actions">
                <button
                  className="download-button"
                  disabled={activeGhostRows.length === 0}
                  onClick={handleDownload}
                  type="button"
                >
                  Download list
                </button>
                <span className="count-badge">
                  {analysisMemo.ghostRows.length}
                </span>
              </div>
            </div>

            {activeGhostRows.length > 0 ? (
              <div className="ghost-callout">
                <GhostIcon size={28} />
                <div className="ghost-callout__copy">
                  <p>
                    {activeGhostRows.length} forgotten charge
                    {activeGhostRows.length === 1 ? "" : "s"} quietly costing you
                    {" "}
                    ~{formatCurrency(analysisMemo.annualGhostCost)} per year
                  </p>
                  <span>Estimate based on the observed billing rhythm in your file.</span>
                </div>
              </div>
            ) : null}

            <div className="merchant-list">
              {activeGhostRows.map((row) => (
                <MerchantRow
                  isDismissed={false}
                  key={row.merchant}
                  onDismiss={dismissMerchant}
                  row={row}
                />
              ))}
            </div>

            {dismissedGhostRows.length > 0 ? (
              <div className="known-charges">
                <span>{dismissedGhostRows.length} marked as known</span>
                <div className="known-charges__actions">
                  {dismissedGhostRows.map((row) => (
                    <button
                      className="undo-button"
                      key={row.merchant}
                      onClick={() => restoreMerchant(row.merchant)}
                      type="button"
                    >
                      Undo {row.merchant}
                    </button>
                  ))}
                </div>
              </div>
            ) : null}
          </section>

          <section className="panel">
            <div className="panel__header">
              <div>
                <span className="panel-kicker panel-kicker--regular">
                  Regulars
                </span>
                <h2>Expected bills that keep coming</h2>
                <p>These look intentional — bills you likely recognise.</p>
              </div>
            </div>
            <div className="merchant-list">
              {analysisMemo.regularRows.map((row) => (
                <MerchantRow
                  isDismissed={false}
                  key={row.merchant}
                  onDismiss={dismissMerchant}
                  row={row}
                />
              ))}
            </div>
          </section>

          <section className="panel">
            <div className="panel__header">
              <div>
                <span className="panel-kicker">Timeline</span>
                <h2>Recent repeated charges</h2>
              </div>
            </div>
            <div className="timeline-grid">
              {analysisMemo.timelineTransactions.map((transaction) => (
                <article
                  className="timeline-card"
                  key={`${transaction.merchant}-${transaction.date}-${transaction.amount}`}
                >
                  <strong>{transaction.merchant}</strong>
                  <span>{formatCurrency(Math.abs(transaction.amount))}</span>
                  <span>{timelineDateFormatter.format(new Date(transaction.date))}</span>
                </article>
              ))}
            </div>
          </section>
        </section>
      ) : null}

      {!analysisState.loading && !analysisState.result ? (
        <section aria-live="polite" className="empty-state">
          <GhostIcon size={48} />
          <p>
            No ghosts found yet — upload a bank file to scan for forgotten
            charges
          </p>
        </section>
      ) : null}
    </main>
  );
}
