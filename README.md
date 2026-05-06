# skillCodex

`skillCodex` is a separate validation workspace for the Ghostbill project.

The main source project is the sibling repository `GhostbillApp`. In that main project, the product direction, prompts, and implementation expectations were established first. From those prompts, Ghostbill-specific Codex skills were derived. This repository exists to test those skills in isolation and verify whether they can recreate the same Ghostbill application structure and behavior as the main project.

## What This Repository Is Testing

- Whether the Codex Ghostbill skills can reproduce the same application flow as `GhostbillApp`
- Whether the backend and frontend generated from the skills stay aligned with the original prompt/spec intent
- Whether the resulting app is close enough to the main project to be considered a faithful reconstruction

## What's In This Workspace

- `backend/` - ASP.NET Core API for transaction ingestion and recurring-expense analysis
- `frontend/ghostbill-ui/` - React + TypeScript + Vite frontend for upload and result presentation
- `.agents/skills/` - local Ghostbill Codex skills used to drive implementation in this workspace
- `IMPLEMENTATION_PLAN.md` - implementation planning notes for this repo
- `CHANGELOG.md` - short history of delivered work in this repo

## Relationship To `GhostbillApp`

The intended workflow is:

1. Define the Ghostbill application requirements and prompts in `GhostbillApp`
2. Derive reusable Codex skills from those prompts
3. Use those skills here in `skillCodex` to rebuild the app in a fresh workspace
4. Compare the result here against `GhostbillApp` for fidelity in structure, features, and behavior

This means `skillCodex` is not the primary product repository. It is the repo used to validate the prompt-to-skill-to-application pipeline.

## Local Development

### Backend

From `backend/`:

```bash
dotnet restore Ghostbill.slnx
dotnet build Ghostbill.slnx
dotnet run --project src/Ghostbill.Api
```

The API defaults to `http://localhost:5172`.

### Frontend

From `frontend/ghostbill-ui/`:

```bash
npm install
npm run dev
```

To create a production build:

```bash
npm run build
```

The frontend API client defaults to `http://localhost:5172` and can be overridden with `VITE_API_BASE_URL`.

## Notes

- Local transaction files under `transactions/` are excluded from version control for privacy.
- Build outputs and dependency directories are excluded from git so the repository stays focused on source, skills, and project documentation.
