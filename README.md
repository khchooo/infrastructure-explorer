# Infrastructure Explorer

Internal bank infrastructure catalog, architecture knowledge platform, and interactive architecture map (**`M2`–`M5B` Core Architecture Platform**: Unified ASH Corporate Light/Dark Workspace, Infrastructure Portfolio Overview, 12-Category Browse, Object Library, Architecture Builder with Presentation Zones & Undo/Redo, Enterprise Map & Dependency Explorer, Scoped Object Detail, API Catalog, `EN`/`HY`/`RU` UI, and 7-domain synthetic portfolio including Enterprise AI Agent) on **React + TypeScript (Vite)**, **ASP.NET Core (.NET 10 LTS)**, and **PostgreSQL 16+**.

## Quick Start (Local / Remote Development)

All fixtures and identities are **100% synthetic** (`Bambuchabank`). Synthetic Dev Auth is strictly refused outside `ASPNETCORE_ENVIRONMENT=Development`.

### Prerequisites
- **.NET 10 LTS SDK**
- **Node.js 26 LTS** and npm
- **PostgreSQL 16.16** (local instance or `docker compose up -d postgres`)

### 1. Start PostgreSQL 16
Using Docker Compose:
```bash
docker compose up -d postgres
```
For a local PostgreSQL installation, use a dedicated synthetic development instance on port 5432. Set `ConnectionStrings__DefaultConnection` for the API if its local connection differs from the Compose example. The integration fixture resets the dedicated `infra_explorer_test` database.

### 2. Apply Migrations & Seed Synthetic Data (Idempotent)
```bash
dotnet run --project backend/src/InfrastructureExplorer.Api -- --migrate --seed
```
Running this command repeatedly is safe: EF Core skips already-applied migrations and the deterministic seeder preserves canonical UUIDs (`SVC-AUTH-TOKEN`, `APP-DIGITAL-BANKING`, `APP-AI-AGENT`, etc.).

### 3. Run the Backend API (`.NET 10`, port `5080`)
```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project backend/src/InfrastructureExplorer.Api --urls http://127.0.0.1:5080
```

### 4. Run the Frontend Catalog UI (React + Vite, port `5173`)
```bash
cd frontend
npm ci
npm run dev
```
Open `http://127.0.0.1:5173` (or `http://localhost:5173`). Use the **Synthetic Dev Identity** switcher in the header (`editor-core`, `editor-payments`, `viewer-core`, `admin-sec`) to test workspace scoping, reuse grants, and default-OFF sensitive projection.

### Catalog write behavior

- `POST /api/v1/object-types` accepts a type definition from an identity with Admin access across all workspaces. Declared attributes support strings, numbers, booleans, and enums. On creation and update, the API checks required fields and rejects invalid values.
- `POST /api/v1/objects/{id}/clone` takes a new key and title, a destination workspace, and an optional parent. It preserves type and classification, copies only attributes explicitly marked cloneable in the type schema, and allocates a new canonical UUID. Editor access to the destination and permission to use the source there are required.
- Moves, updates, and `POST /api/v1/objects/{id}/retire` require the current row version. On HTTP 409, reload the object before retrying. A retired object retains its identity and stays outside the active catalog.
- Object detail, mutations, and relationship lookups return the same HTTP 404 for missing and hidden objects. A caller who can read an object receives HTTP 403 when they lack permission for the requested action.
- Explicit sensitive relationship reveal requests are audited, including requests made through object detail. Audit entries contain the actor, applicable IDs, timestamp, and outcome. Sensitive field values are excluded.

### 5. Rerun Verification Checks
```bash
# Backend build + PostgreSQL 16 integration & security test suite
dotnet test backend/InfrastructureExplorer.slnx --verbosity normal

# Frontend formatting, lint, TypeScript check, build, and Vitest
cd frontend && npm run format:check && npm run lint && npm run build && npm test

# Verify repeatable migrations + seeding
dotnet run --project backend/src/InfrastructureExplorer.Api -- --migrate --seed
```

## Architecture Builder

Open **Architecture Builder** from the catalog or visit `/builder` on the same local frontend. Choose an editor identity and create a diagram in an editable workspace. Add canonical objects from the catalog, arrange them, and connect placements with a catalog relationship. Save before publishing. For a four-eyes diagram, submit as the editor, approve as a different workspace Admin, and publish the approved draft. Published releases are available from Version history.

## Enterprise Map & Dependency Explorer

Open **Enterprise Map** from the catalog or visit `/enterprise-map` to explore the unified architecture graph built strictly from authorized active published releases (unpublished drafts are excluded). Press `Ctrl+K` to search published objects, filter by workspace, category, or relationship type, and select any canonical object to launch **Dependency Explorer** with `Both`, `Upstream (Dependents)`, or `Downstream (Dependencies)` bounded traversal (`1`–`4` hops) plus incremental branch expand/collapse. Click any object or relationship provenance link to open its exact immutable published release in `/builder` and return via **Back to Enterprise Map** with navigation and canvas state restored.

## Scoped Object Detail, API Catalog, EN/HY/RU Localization & Enterprise AI Agent

Open **Detailed View** from the catalog, Architecture Builder, Enterprise Map, or directly at `/object-detail`:
- **Scoped internal view (`AC-005`, `BR-006`):** The **Internal Services** React Flow canvas renders only authorized direct containment children of the selected canonical object and edges between those direct children—never peers, parents, grandchildren, or external systems. Select any child with sub-services (such as `SVC-AI-ORCHESTRATOR`) to drill down recursively, and click **Back** to restore the previous object, tab, selection, and viewport.
- **Separate External Dependencies & API Catalog:** Inspect upstream callers and downstream external dependencies on **External Dependencies**, and provided/consumed API contracts (`GET`/`POST /api/v1/apis`, `POST /api/v1/apis/{apiId}/consumers`) on **APIs Provided & Consumed**.
- **EN / ՀՅ / РУ Localization (`NFR-13`):** Switch languages live across all four views via the header `EN` | `ՀՅ` | `РУ` control (persisted in `localStorage`). Canonical banking/architecture terms are documented in `docs/LOCALIZATION_GLOSSARY.md`.
- **Enterprise AI Agent Synthetic Reference Product:** Seeding (`--migrate --seed`) idempotently populates the 100% synthetic `APP-AI-AGENT` product (`GW-AI-API`, `SVC-AI-ORCHESTRATOR` with sub-services `SVC-AI-TOOL-ROUTER` & `SVC-AI-PROMPT-BUILDER`, `SVC-AI-GUARDRAIL`, `DB-AI-VECTOR-INDEX`, `SVC-AI-MODEL-GW`, Restricted `DB-AI-AUDIT-STORE`, internal/external relationships, and 6 synthetic API contracts).

## Repository Structure

- `backend/` — `.NET 10` modular monolith (`Domain`, `Infrastructure` with EF Core PostgreSQL migrations & seeder, `Api`, `Tests`).
- `frontend/` — React + TypeScript (Vite) catalog, Architecture Builder, Enterprise Map, and Scoped Object Detail UI with offline V4 dark-navy styling and `EN`/`HY`/`RU` translations under `src/i18n/translations/`.
- `docker-compose.yml` & `.env.example` — Repeatable synthetic local PostgreSQL setup (zero real credentials).
- `AGENTS.md` & `.agents/skills/` — Antigravity rules, role routing, and 12 reusable specialist skills.
- `docs/` — Planning and architecture documents:
  - `docs/CODEX_SKILL_PACK.md` — Optional Codex tooling and security-first rollout guide.
  - `docs/PROJECT_BRIEF.md` — Product scope, data-source separation, and open decisions.
  - `docs/MILESTONES.md` — Delivery plan (`M0`–`M8` + post-pilot `M9` Failure Simulation).
  - `docs/ARCHITECTURE_BASELINE.md` — M1 prototype audit, `E2E-M1-01` acceptance scenario, core graph/versioning model.
  - `docs/DECISIONS.md` — Confirmed and open architecture decisions (`OQ-01`–`OQ-22`).
  - `docs/LOCALIZATION_GLOSSARY.md` — Proposed `EN`/`HY`/`RU` terminology glossary and Enterprise AI Agent walkthrough.
  - `docs/IMPLEMENTATION_STATUS.md` — Current milestone state, verified command evidence, and blockers.
  - `docs/TECHNICAL_REQUIREMENTS.md` & `docs/GOVERNANCE_ROADMAP.md` — Detailed v1.0 baseline and v1.1 proposed governance extension.
- `reference/Infrastructure_Explorer_Concept_v4.html` — Standalone visual reference (preserved unchanged).
- `CODEX_FIRST_TASK.md` & `Infrastructure_Explorer_Codex_Package.zip` — Preserved starter artifacts.

## Safety Boundaries

- **Synthetic data only:** Never commit real bank names, internal IPs, credentials, or production exports.
- **Architecture Mode default:** No default `Healthy` status; live monitoring and Jira integrations are optional (`M6`–`M7`).
- **One milestone per branch/PR:** Keep `main` unchanged until reviewed; no unapproved production deployment.
