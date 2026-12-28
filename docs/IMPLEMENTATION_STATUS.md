# Implementation status

Status: `M0` (`802e01e`) and `M1` (`730ba4e`) merged on `main`; **`M2` (Object Catalog & Graph Foundation)** implemented and verified on branch `feature/m2-object-catalog` (pending human review). `reference/Infrastructure_Explorer_Concept_v4.html` and `Infrastructure_Explorer_Codex_Package.zip` remain untouched.

| Milestone | Status | Scope / Evidence | Blockers |
|---|---|---|---|
| `M0` | **Completed** (`main` @ `802e01e`, PR #1) | Root `AGENTS.md`, 12 skills under `.agents/skills/`, `docs/PROJECT_BRIEF.md`, `docs/MILESTONES.md`, extracted baseline docs & V4 reference | None |
| `M1` | **Completed** (`main` @ `730ba4e`, PR #2) | `docs/ARCHITECTURE_BASELINE.md`, `E2E-M1-01` scenario, core graph/versioning model, architecture decisions | None |
| `M2` | **Ready for review** (`feature/m2-object-catalog`) | `.NET 10 LTS` modular monolith (`Domain`/`Infrastructure`/`Api`/`Tests`), EF Core PostgreSQL 16 migrations + recursive-CTE cycle trigger, server-side RBAC + workspace scope + 3-tier classification + default-OFF DTO projection, deterministic `E2E-M1-01` synthetic seed, React + TypeScript (Vite) catalog UI, 9/9 backend PostgreSQL tests, 1/1 frontend test, 5/5 browser smoke test checks | Human review & merge of M2 draft PR |
| `M3` | Not started (Next) | Architecture Builder canvas with draft and publish workflow (`Release` + `ReleaseItem` immutable manifests) | Approve `OQ-03c` (React Flow + ELK.js) and `OQ-02`/`OQ-09` (publication/review policy) before M3 |
| `M4` | Not started | Enterprise Map, Dependency Explorer, and published relationship provenance | Complete `M3` |
| `M5` | Not started | Scoped Object Details, API catalog, `EN`/`HY`/`RU` UI, Enterprise AI Agent reference product | Complete `M4`; confirm `OQ-11` |
| `M6`–`M7` | Not started (Optional) | Read-only Jira Assets & debt links (`M6`), Live Status fixture monitoring adapter (`M7`) | Optional post-core; resolve `OQ-07`, `OQ-13`, `OQ-16`, `OQ-17` before real connectors |
| `M8` | Not started | Corporate SSO/OIDC, step-up reveal policy, audit hardening, deployment readiness, pilot acceptance | Resolve `OQ-04` (corporate IdP), `OQ-05` (step-up), `OQ-06`, `OQ-10`, `OQ-14`, `OQ-20` |
| `M9` | Post-pilot (`OQ-21` confirmed) | Isolated Failure Simulation (§8) and saved presentation scenarios | Complete pilot (`M8`); confirm `OQ-12` |

## `E2E-M1-01` Coverage Status After `M2`

- **Proven in `M2`:**
  - Canonical UUID creation and stable idempotent seeding for `SVC-AUTH-TOKEN` (`22222222-2222-2222-2222-222222222202`), `APP-DIGITAL-BANKING` (`...2203`), and `APP-AI-AGENT` (`...2204`).
  - Typed directional relationships (`REL-001`, `REL-002`, `REL-003`, `REL-004`) with server-side endpoint-type validation (`AC-009`).
  - Single-parent containment hierarchy with both transactional and PostgreSQL trigger cycle rejection (`AC-006`).
  - Explicit cross-workspace reuse grants (`GRANT-001` authorizing `WS-BAMBUCHA-PAYMENTS` to reuse `SVC-AUTH-TOKEN` while denying editing canonical `SVC-AUTH-TOKEN` and denying ungranted access/linking to `APP-AI-AGENT` and `SVC-VAULT-HSM`, `AC-025`).
  - Server-side RBAC, 3-tier classification filtering (`Internal` / `Restricted` / `HighlyRestricted`), default-OFF DTO sensitive projection across list/search/detail/relationships (`AC-021`, `AC-022`, `AC-023`, `AC-039`), and startup refusal when Dev Auth is enabled outside `Development`.
- **Remaining Pending (Intentionally Out of Scope for `M2`):**
  - Diagram placements (`DIA-CHANNELS-01`, `DIA-AI-AGENT-01`), independent per-diagram layout coordinates, draft editing, and atomic immutable publication (`REL-MAN-01`/`02`/`03`) → **`M3`**.
  - Published-only Dependency Explorer traversal, upstream/downstream filtering, clickable source-diagram provenance links, and draft-edit isolation verification against published Dependency Explorer views → **`M4`**.

## M2 Verified Checks & Commands (`2026-12-22`)

- **Remote stack verification:** `.NET SDK 10.0.115`, `Node.js v22.23.5`, `PostgreSQL 16.16` verified locally with zero build blockers (transitive `System.Security.Cryptography.Pkcs` NuGet advisory resolved to `11.0.1`, 0 build warnings).
- **Migrations & repeatable seed:** `dotnet run --project backend/src/InfrastructureExplorer.Api -- --migrate --seed` executed twice against PostgreSQL 16 `infra_explorer` — both migrations (`InitialObjectCatalog`, `AddContainmentCycleTrigger`) applied cleanly; second run reported database up-to-date with zero duplicate rows and unchanged canonical UUIDs.
- **Backend integration & security tests:** `dotnet test backend/InfrastructureExplorer.slnx --verbosity normal` — **9/9 passed** (0 warnings, 0 errors) against live PostgreSQL 16 (`infra_explorer_test`), covering repeatable seeding, API + DB trigger containment cycles, invalid relationship endpoints, authorized cross-workspace reuse vs. denied access/edit, 3-tier classification & default-OFF sensitive projection, and startup refusal with Dev Auth in `Production`/`Staging`.
- **Frontend build & unit tests:** `cd frontend && npm run build && npm test` — TypeScript check (`tsc --noEmit`), Vite production build (`dist/`), and Vitest (`1/1 passed`) succeeded cleanly.
- **Live browser smoke test (`http://127.0.0.1:5173`):** **5/5 checks passed** — verified Architecture Mode with 0 `Healthy` labels and 0 unexpected console errors, `editor-core` (7 objects + authorized reveal/redact toggle on `SVC-AUTH-TOKEN`), `editor-payments` (2 objects with `Reused via grant` badge and ungranted objects omitted), and `viewer-core` (5 objects with `DB-LEDGER-CORE` and `+ New Object` hidden + `403` denial reverting sensitive toggle to OFF).

- **2026-12-28 (developer tooling review branch `setup/codex-skill-pack`):** Added opt-in text-only Ponytail and Unslop project adaptations with upstream attribution, preserved existing 12 roles, and documented five pending external tool installations and review gates in `docs/CODEX_SKILL_PACK.md`. Reviewed instruction text and compatibility with repository constraints; local SkillSpector scans and Codex discovery verification remain pending. No application code, milestone status, or gate changes.
