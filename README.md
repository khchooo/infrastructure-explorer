# Infrastructure Explorer

Internal bank infrastructure catalog, architecture knowledge platform, and interactive architecture map. Currently implementing **`M2` (Object Catalog & Graph Foundation)** on **React + TypeScript (Vite)**, **ASP.NET Core (.NET 10 LTS)**, and **PostgreSQL 16+**.

## Quick Start (M2 Local / Remote Development)

All fixtures and identities are **100% synthetic** (`Bambuchabank`). Synthetic Dev Auth is strictly refused outside `ASPNETCORE_ENVIRONMENT=Development`.

### Prerequisites
- **.NET 10 LTS SDK** (verified `10.0.115`)
- **Node.js 22+** & **npm** (verified `v22.23.5`)
- **PostgreSQL 16+** (either local PostgreSQL service or `docker compose up -d postgres`)

### 1. Start PostgreSQL 16
Using Docker Compose:
```bash
docker compose up -d postgres
```
Or using local Ubuntu/Linux PostgreSQL 16:
```bash
sudo service postgresql start
sudo -u postgres psql -c "ALTER USER postgres WITH PASSWORD 'postgres';"
sudo -u postgres psql -c "CREATE DATABASE infra_explorer;"
sudo -u postgres psql -c "CREATE DATABASE infra_explorer_test;"
```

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
npm install
npm run dev
```
Open `http://127.0.0.1:5173` (or `http://localhost:5173`). Use the **Synthetic Dev Identity** switcher in the header (`editor-core`, `editor-payments`, `viewer-core`, `admin-sec`) to test workspace scoping, reuse grants, and default-OFF sensitive projection.

### 5. Rerun Verification Checks
```bash
# Backend build + PostgreSQL 16 integration & security test suite
dotnet test backend/InfrastructureExplorer.slnx --verbosity normal

# Frontend TypeScript check, production build, and Vitest unit tests
cd frontend && npm run build && npm test

# Verify repeatable migrations + seeding
dotnet run --project backend/src/InfrastructureExplorer.Api -- --migrate --seed
```

## Repository Structure

- `backend/` — `.NET 10` modular monolith (`Domain`, `Infrastructure` with EF Core PostgreSQL migrations & seeder, `Api`, `Tests`).
- `frontend/` — React + TypeScript (Vite) object catalog UI with offline V4 dark-navy styling and externalized `src/i18n/en.ts`.
- `docker-compose.yml` & `.env.example` — Repeatable synthetic local PostgreSQL setup (zero real credentials).
- `AGENTS.md` & `.agents/skills/` — Antigravity rules, role routing, and 12 reusable specialist skills.
- `docs/` — Planning and architecture documents:
  - `docs/CODEX_SKILL_PACK.md` — Optional Codex tooling and security-first rollout guide.
  - `docs/PROJECT_BRIEF.md` — Product scope, data-source separation, and open decisions.
  - `docs/MILESTONES.md` — Delivery plan (`M0`–`M8` + post-pilot `M9` Failure Simulation).
  - `docs/ARCHITECTURE_BASELINE.md` — M1 prototype audit, `E2E-M1-01` acceptance scenario, core graph/versioning model.
  - `docs/DECISIONS.md` — Confirmed and open architecture decisions (`OQ-01`–`OQ-22`).
  - `docs/IMPLEMENTATION_STATUS.md` — Current milestone state, verified command evidence, and blockers.
  - `docs/TECHNICAL_REQUIREMENTS.md` & `docs/GOVERNANCE_ROADMAP.md` — Detailed v1.0 baseline and v1.1 proposed governance extension.
- `reference/Infrastructure_Explorer_Concept_v4.html` — Standalone visual reference (preserved unchanged).
- `CODEX_FIRST_TASK.md` & `Infrastructure_Explorer_Codex_Package.zip` — Preserved starter artifacts.

## Safety Boundaries

- **Synthetic data only:** Never commit real bank names, internal IPs, credentials, or production exports.
- **Architecture Mode default:** No default `Healthy` status; live monitoring and Jira integrations are optional (`M6`–`M7`).
- **One milestone per branch/PR:** Keep `main` unchanged until reviewed; no unapproved production deployment.
