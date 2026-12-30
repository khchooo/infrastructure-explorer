# Infrastructure Explorer

Internal bank infrastructure catalog, architecture knowledge platform, and interactive architecture map (**`M2`–`M5C` Core Architecture Platform**: Unified ASH Corporate Light/Dark Workspace, Unified React Flow Graph Engine with SVG `<animateMotion>` Flow Particles & Traffic-Flow Dimming, Read-Only Published Architecture View, Domain-to-Shared-Object Enterprise Map, Dedicated Dependency Explorer, Multilevel Scoped Object Detail, Streamlined Architecture Builder, API Catalog, `EN`/`HY`/`RU` UI, and expanded 7-domain synthetic portfolio) on **React + TypeScript (Vite)**, **ASP.NET Core (.NET 10 LTS)**, and **PostgreSQL 16+**.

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

## Published Architecture View & Architecture Builder

- **Published Architecture View (`/diagram`):** Clicking any domain on **Overview** (`/`) or **Enterprise Architecture** (`/architecture`) opens the clean read-only Published Architecture View with `Published · v2` release indicators, real defined recovery metadata (`RTO`), animated SVG `<animateMotion>` logical flow particles, intelligent traffic-flow category dimming (preserving layout and unrelated edges), `Find on diagram` centering, a slide-over `Object Details` drawer (closed by default), and an explicit **Edit diagram** action for authorized editors.
- **Architecture Builder (`/builder`):** Clicking **Edit diagram** opens the diagram's editable draft directly (`/builder?diagram=<id>&mode=draft`). Create or reuse canonical objects, connect via canvas handles or the Connection Form dialog, add presentation zones, run zone-respecting ELK Auto-Layout, use 1-drag = 1-step **Undo/Redo**, toggle **Preview**, save drafts with optimistic concurrency, and publish immutable releases (direct or four-eyes approval).

## Enterprise Map & Dependency Explorer

- **Enterprise Map (`/enterprise-map`):** Opens on the **Domain & Shared Objects** board backed by server-authorized `GET /api/v1/enterprise-map/domains`, showing architecture domain summaries, shared canonical objects reused across multiple published domains, and undirected dashed membership curves visually distinct from typed infrastructure relationships. Switch to **Unified Topology** for the full published enterprise graph.
- **Dependency Explorer (`/dependency-explorer`):** Focus any canonical object to traverse **Both**, **Upstream (Dependents)**, or **Downstream (Dependencies)** (`1`–`4` hops) with relationship-type filters, incremental branch expand/collapse, a slide-over inspector, and a **Relationships and published sources** provenance table linking straight to the exact immutable published release in `/diagram` with full **Back** state restoration.

## Scoped Object Detail, API Catalog, EN/HY/RU Localization & Expanded 7-Domain Portfolio

Open **Detailed View** from the slide-over inspector, catalog, Architecture Builder, Enterprise Map, or directly at `/object-detail`:
- **Multilevel scoped drill-down (`AC-005`, `BR-006`):** Renders only authorized direct containment children and internal edges using the unified `frontend/src/graph/` engine (including 4-level Jira Data Center `Jira DC → Jira Node 01 → Jira Application Core → Workflow Engine` and 3-level Enterprise AI Agent `AI Agent → Model Gateway → GPU Server A → Hardware Components`). **Back to parent** restores exact diagram, release, selection, viewport, flow filter, search term, and inspector state after server-side re-authorization.
- **Separate External Dependencies & API Catalog:** Inspect upstream callers and downstream external dependencies on **External Dependencies**, and provided/consumed API contracts (`GET`/`POST /api/v1/apis`, `POST /api/v1/apis/{apiId}/consumers`) on **APIs Provided & Consumed**.
- **EN / ՀՅ / РУ Localization & ASH Themes (`NFR-13`, `DEC-03`):** Switch languages (`EN` | `ՀՅ` | `РУ`) and ASH Corporate Light (default) / Dark themes live across all views; toggle **Present** (exit with `Escape`) for distraction-free presentations without losing navigation state.
- **Expanded 7-Domain Synthetic Portfolio (`--migrate --seed`):** Idempotently seeds all 7 synthetic Bambuchabank domains (`Jira Data Center`, `Digital Channels`, `Payments Switching`, `Data Center & DR`, `Core Ledger`, `Enterprise Identity & Access`, `Enterprise AI Agent`) with immutable `v1` and enriched `v2` published releases and zero real bank data.

## Read-Only Jira Assets Inventory & Technical Debt Links (`M6`, Fixture-First)

Open **Technical Debt** from the Governance sidebar or visit `/tech-debt`:
- **Read-only separation (`DEC-AGY-02`, `GOV-TD-001`–`GOV-TD-011`):** Backed by a 100% synthetic fixture connector (`Integrations:Jira:ConnectorMode=SyntheticFixture`) storing external mappings in dedicated PostgreSQL tables (`jira_asset_mappings`, `jira_tech_debt_items`, `jira_tech_debt_object_links`, `external_sync_runs`). Importing Jira Assets never silently overwrites authoritative Explorer architecture facts; owner drift is surfaced explicitly as a `Conflict` while canonical Explorer records remain intact.
- **Idempotency & outage safety (`GOV-TD-001`, `GOV-TD-008`):** Keyed by stable `(jira_instance_id, external_asset_id)` / `(jira_instance_id, jira_issue_id)` so Jira key renames update in place without duplicates; upstream outages preserve previously synced records marked **Stale** rather than resolving debt.
- **Optional diagram overlay (`GOV-TD-003`):** On `/diagram`, toggle **Debt overlay** (OFF by default) to display server-authorized severity/count badges per node without affecting Architecture Mode. Disable via `Integrations__Jira__Enabled=false` to verify core `M2`–`M5C` workflows degrade cleanly.

## Live Status Monitoring Adapter (`M7`, Opt-In Fixture-First)

Open **Live Status & Checks** from the Governance sidebar (`/live-status`) or switch the operating mode on `/diagram` from **Architecture Mode** (default) to **Live Status**:
- **Architecture Mode default (`AC-016`):** Live Status is **OFF by default**. Diagrams always open in Architecture Mode with logical flows and zero default `"Healthy"` labels. Disabling the adapter (`Integrations__LiveStatus__Enabled=false`) or encountering an adapter outage leaves all `M2`–`M6` workflows unaffected.
- **Central read-only fixture adapter (`DEC-AGY-02`, `OQ-13`):** Backed by `ILiveStatusMonitoringAdapter` + 100% synthetic `SyntheticMonitoringFixtureAdapter` (`Integrations:LiveStatus:ConnectorMode=SyntheticFixture`) with zero network scans, direct host probes, SSH, remediation, or live credentials. Object-to-check mappings are stored separately in `monitoring_check_mappings` without mutating canonical `catalog_objects` or published diagrams.
- **Deterministic normalization & explicit freshness:** Fresh mapped observations normalize to `Operational`, `Degraded`, `Unavailable`, or `Maintenance` with explicit `Observed at` and `Fetched at` UTC timestamps and worst-case multi-check rollup (`Unavailable > Degraded > Unknown > Maintenance > Operational`). Expired TTL payloads or adapter outages transition deterministically to **`Unknown`**; unmapped objects display **`Unmonitored`** — `Healthy` is never inferred.

## Access Control, Immutable Audit & Pilot Readiness (`M8`)

Open **System settings** (`/admin-settings`) or **Audit log** (`/admin-audit`) from the Administration sidebar:
- **Corporate OIDC & Production Guard (`OQ-04`, `AC-039`):** Standards-compliant RS256/ES256 JWT Bearer validation (`OidcBearerTokenValidator` + `OidcClaimsUserMapper`) with zero unapproved third-party dependencies. `DevAuthStartupGuard` refuses to boot with `Auth__EnableSyntheticDevAuth=true` or missing HTTPS `OidcAuthority`/`OidcAudience` outside `Development`.
- **Immutable Audit Trail (`AC-036`):** PostgreSQL trigger `trg_audit_events_immutable` blocks `UPDATE` and `DELETE` on `audit_events`. `/admin-audit` is server-restricted to `Auditor` (`auditor-sec`) and workspace `Admin` (`admin-sec`) identities and records correlation IDs without secret values.
- **Timed Sensitive Reveal, Sanitized Export & Reuse-Grant Revocation (`AC-022`, `AC-023`, `AC-026`, `AC-027`):** Manage timed reveal sessions (`/api/v1/sensitive-access/{status,reveal,hide}`), download server-reauthorized sanitized JSON snapshots (`/api/v1/exports/architecture`, omitting restricted fields and drafts by default), and revoke cross-workspace reuse grants immediately.
- **Operations & Backup/Restore Verification (`AC-037`):** Verify isolated PostgreSQL backup/restore and trigger integrity with `./scripts/verify-backup-restore.sh`; see `docs/RUNBOOK.md`, `docs/SECURITY_REVIEW_M8.md`, `docs/PILOT_UAT_CHECKLIST.md`, and `docker-compose.prod.example.yml`.

## Isolated Failure Simulation & Presentation Scenarios (`M9`)

Open **Disaster simulator** (`/simulator`) or **Presentation builder** (`/presentations`) from the sidebar:
- **Explicit `DependencyRule` Quorum Engine (`AC-010`, `AC-017`–`AC-020`):** Server-side `DeterministicSimulationEngine` evaluates assumed component failures (`DirectlyFailed`, `Unknown`, `AssumedAvailable`) strictly against persisted `dependency_rules` (`ALL`, `ANY`, `K_OF_N`; `Required` vs. `Optional`). Visual communication arrows and containment parents never infer failure propagation (`AC-010`). Hard-dependency cycles are rejected server-side (`AC-019`) while cyclic communication graphs remain permitted.
- **Isolated & Honest Outcomes (`AC-020`, `AC-024`):** Simulation runs purely against published snapshots with zero network probes, zero real infrastructure calls, and zero canonical state mutations. Outcomes use explicit `Assumed Baseline`, `Directly Failed`, `Unavailable`, `Redundancy Degraded`, `Optional Degraded`, and `Unknown` states — `Unknown` is never treated as available, `"Healthy"` is never defaulted, and unauthorized/hidden providers evaluate fail-closed as `Unknown` without disclosing hidden objects or paths.
- **Saved Scenarios & Pinned Presentation Player (`AC-034`):** Save and replay named failure scenarios (`/api/v1/scenarios`) and assemble slide decks (`/api/v1/presentations`) pinned to exact immutable `builder_releases.id` snapshots unaffected by working draft edits. Fullscreen playback enforces **Sensitive Mode Forced OFF** and supports keyboard navigation (`ArrowLeft` / `ArrowRight` / `Escape`).

## Repository Structure

- `backend/` — `.NET 10` modular monolith (`Domain`, `Infrastructure` with EF Core PostgreSQL migrations, `M2`–`M9` seeders, deterministic failure simulation engine, fixture Jira & Live Status connectors, and security/audit hardening, `Api`, `Tests`, `Dockerfile`).
- `frontend/` — React 19 + TypeScript (Vite) application with unified React Flow graph engine (`src/graph/`), ASH Corporate Light/Dark design tokens (`src/ash-theme.css`), `EN`/`HY`/`RU` translations (`src/i18n/translations/`), `Dockerfile`, `nginx.conf`, and routes `/`, `/architecture`, `/diagram`, `/enterprise-map`, `/dependency-explorer`, `/browse`, `/object-detail`, `/builder`, `/catalog`, `/design-tools`, `/tech-debt`, `/live-status`, `/simulator`, `/presentations`, `/admin-settings`, `/admin-audit`.
- `scripts/verify-backup-restore.sh` — Isolated synthetic PostgreSQL backup/restore & trigger integrity verification (`AC-037`).
- `docker-compose.yml`, `docker-compose.prod.example.yml` & `.env.example` — Repeatable local synthetic and reference internal pilot container setup (zero real credentials).
- `AGENTS.md` & `.agents/skills/` — Antigravity rules, role routing, and 12 reusable specialist skills.
- `docs/` — Planning, operational, security, user manuals, and architecture documents:
  - `docs/user-manual/USER_MANUAL_EN.md` — Complete English User Manual covering every page, logic rule, and live screenshot.
  - `docs/user-manual/USER_MANUAL_HY.md` — Complete Armenian User Manual (`Հայերեն`) covering every page, logic rule, and Armenian-UI screenshot.
  - `docs/RUNBOOK.md` — M8 operational deployment, OIDC configuration, health checks, and backup/restore runbook.
  - `docs/SECURITY_REVIEW_M8.md` — M8 security review, `AC-021`–`AC-039` traceability, and `.NET`/`npm` dependency & license inventory.
  - `docs/PILOT_UAT_CHECKLIST.md` — Human InfoSec/Architecture/Operations pilot go/no-go checklist.
  - `docs/UX_PARITY_MATRIX.md` — M5C side-by-side live reference comparison, priorities, corrections, and acceptance criteria.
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
