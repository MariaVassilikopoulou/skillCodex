# Ghostbill Implementation Plan

Status: scaffold only. No feature implementation has been started yet.

## Baseline Inventory

- Workspace is greenfield apart from the local Ghostbill skill definitions in `skills-codex/`.
- There is no existing backend, frontend, git repository, API contract implementation, or frozen `CsvParsingService`.
- Because no legacy baseline exists, the fullstack spec's greenfield scaffolding rule applies.

## Target Project Structure

```text
backend/
  src/
    Ghostbill.Api/
      Analysis/
      Contracts/
      Controllers/
      Models/
      Parsing/
        Abstractions/
        Parsers/
        Resolution/
        Shared/
  tests/
    Ghostbill.Api.Tests/
      Analysis/
      Integration/
      Parsing/

frontend/
  ghostbill-ui/
    public/
    src/
      services/
```

## Fixed Paths From The Spec

The following backend files must be created exactly at these paths during implementation:

1. `backend/src/Ghostbill.Api/Parsing/Abstractions/ITransactionFileParser.cs`
2. `backend/src/Ghostbill.Api/Parsing/Resolution/ParserResolutionService.cs`
3. `backend/src/Ghostbill.Api/Parsing/Parsers/CsvFileParserAdapter.cs`
4. `backend/src/Ghostbill.Api/Parsing/Parsers/ExcelParsingService.cs`
5. `backend/src/Ghostbill.Api/Parsing/Parsers/JsonParsingService.cs`
6. `backend/src/Ghostbill.Api/Parsing/Parsers/PdfParsingService.cs`
7. `backend/src/Ghostbill.Api/Parsing/Parsers/IPdfTransactionExtractionStrategy.cs`
8. `backend/src/Ghostbill.Api/Parsing/Parsers/ColumnLayoutPdfStrategy.cs`
9. `backend/src/Ghostbill.Api/Parsing/Parsers/SequentialTablePdfStrategy.cs`
10. `backend/src/Ghostbill.Api/Parsing/Parsers/RegexRowPdfStrategy.cs`
11. `backend/src/Ghostbill.Api/Parsing/Shared/HeaderDetectionService.cs`
12. `backend/src/Ghostbill.Api/Parsing/Shared/ColumnMappingService.cs`
13. `backend/src/Ghostbill.Api/Parsing/Shared/ValueParsingService.cs`
14. `backend/src/Ghostbill.Api/Parsing/Shared/RowMaterializationService.cs`
15. `backend/src/Ghostbill.Api/Parsing/Shared/PdfRowFilter.cs`
16. `backend/src/Ghostbill.Api/Parsing/Shared/HeaderNormalization.cs`
17. `backend/src/Ghostbill.Api/Parsing/Shared/ParsingAliases.cs`

The following frontend files are fixed deliverables:

1. `frontend/ghostbill-ui/src/App.tsx`
2. `frontend/ghostbill-ui/src/App.css`
3. `frontend/ghostbill-ui/src/useFileUpload.ts`
4. `frontend/ghostbill-ui/src/useAnalysisMemo.ts`
5. `frontend/ghostbill-ui/src/useDismissed.ts`
6. `frontend/ghostbill-ui/src/usePrevGhosts.ts`
7. `CHANGELOG.md`

## Execution Plan

### Phase 1: Solution And Contract Scaffold

- Create the .NET solution and backend project files.
- Create the React/Vite app shell and frontend project files.
- Define the shared backend models and DTO shapes required by `POST /api/transactions/analyze`.
- Keep route names, request field names, and response DTO shapes aligned with the spec from the start.

### Phase 2: Analysis Core Before UI

- Implement `Transaction`, recurring merchant aggregation, and `AnalysisResult`.
- Encode the fixed normalization, cadence filters, classification thresholds, and output sort order.
- Add deterministic analysis tests before wiring parsers beyond CSV.

### Phase 3: CSV Baseline And Regression Tests

- Implement the greenfield `CsvParsingService` as the frozen baseline because no legacy service exists.
- Add delimiter detection, header detection, metadata-line handling, quoted-field handling, and encoding fallback.
- Add the mandatory CSV tests, including parity coverage targets for later XLSX and JSON work.

### Phase 4: Additional Parsers In Required Order

- Add `CsvFileParserAdapter` to plug the frozen CSV parser into the format-agnostic pipeline.
- Implement XLSX parsing with ClosedXML using the required worksheet and cell access pattern.
- Implement JSON parsing with the two accepted root shapes and alias mapping rules.
- Implement PDF parsing last with orchestrator precedence `ColumnLayout -> SequentialTable -> RegexRow`.

### Phase 5: API Integration

- Add parser resolution and DI registration.
- Wire the controller entrypoint to validate the uploaded file, select the parser, run analysis, and map exact error codes.
- Preserve the fixed pipeline: `File -> Parser -> List<Transaction> -> Analysis -> AnalysisResult`.

### Phase 6: Frontend Implementation

- Scaffold the Vite React app against the fixed `/services/api.ts` boundary.
- Implement independent `fileState`, `analysisState`, and `requestState` domains with latest-request-wins behavior.
- Build the upload experience, ghost and regular sections, summary cards, timeline, dismiss persistence, and export flow.
- Add `?dev=1` mock mode without modifying `/services/api.ts`.

### Phase 7: Verification

- Run backend build and tests, including CSV/XLSX/JSON parity and the 3 required PDF orchestrator tests.
- Run frontend install and build.
- Confirm the exact hero copy, badge rules, ghost timeline, and localStorage behaviors.

## Key Constraints To Preserve

- Do not place business logic in parser implementations.
- Equivalent CSV, XLSX, JSON, and PDF data must produce equivalent analysis output.
- `CsvParsingService` becomes frozen immediately after the CSV baseline is implemented.
- No OCR for PDFs.
- No new frontend dependencies or UI frameworks.
- No non-deterministic or time-dependent behavior.

## Open Implementation Decisions

- The spec fixes parsing file paths and frontend deliverables, but does not fully dictate names for the non-parser analysis and DTO files. Those will be chosen during Phase 1 while preserving the API contract.
- There is no existing `/services/api.ts` file in this greenfield workspace, so it will need to be created once the frontend shell is scaffolded, then treated as fixed during UI work.
