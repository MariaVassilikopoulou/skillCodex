# Ghostbill Backend

Backend foundation for Ghostbill's transaction analysis API.

## Prerequisites

- .NET SDK 10.0.201 or a compatible .NET 10 SDK

## Setup

1. Change into `backend/`.
2. Restore dependencies with `dotnet restore Ghostbill.slnx`.
3. Build the solution with `dotnet build Ghostbill.slnx`.
4. Run the API locally with `dotnet run --project src/Ghostbill.Api`.

## Test

- Run all backend tests: `dotnet test Ghostbill.slnx`
- Run analysis tests only: `dotnet test tests/Ghostbill.Api.Tests --filter RecurringExpenseAnalysisServiceTests`
- Run parser-resolution tests only: `dotnet test tests/Ghostbill.Api.Tests --filter ParserResolutionServiceTests`

## Current Scope

- API route and error contract are in place
- Recurring-expense analysis foundation is implemented
- Multi-format parser contracts and stubs are scaffolded
- CSV, XLSX, JSON, and PDF parsing behavior is not implemented yet
