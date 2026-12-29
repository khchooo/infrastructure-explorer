# Implementation status

Status: M0, M1, and M2 are merged on `main`. M2 merged through PR #3 at `bac25df`. M3 is under verification on `feature/m3-architecture-builder`.

| Milestone | Status | Scope / Evidence | Blockers |
|---|---|---|---|
| `M0` | **Completed** (`main` @ `802e01e`, PR #1) | Root `AGENTS.md`, 12 skills under `.agents/skills/`, `docs/PROJECT_BRIEF.md`, `docs/MILESTONES.md`, extracted baseline docs & V4 reference | None |
| `M1` | **Completed** (`main` @ `730ba4e`, PR #2) | `docs/ARCHITECTURE_BASELINE.md`, `E2E-M1-01` scenario, core graph/versioning model, architecture decisions | None |
| `M2` | **Completed** (`main` @ `bac25df`, PR #3) | 15 backend tests, frontend build and test, repeatable migration and seed, format and lint, and npm audit passed on the final M2 revision. | None |
| `M3` | **Draft for review** (`feature/m3-architecture-builder`, PR #5) | Architecture Builder canvas, canonical placements, release manifests, and direct or four-eyes publication. | See draft PR #5 for the final head-commit checks and review gate |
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

## Prior M2 verification on `49c4c08` (`2026-12-22`)

- **Remote stack verification:** `.NET SDK 10.0.115`, `Node.js v22.23.5`, `PostgreSQL 16.16` verified locally with zero build blockers (transitive `System.Security.Cryptography.Pkcs` NuGet advisory resolved to `11.0.1`, 0 build warnings).
- **Migrations & repeatable seed:** `dotnet run --project backend/src/InfrastructureExplorer.Api -- --migrate --seed` executed twice against PostgreSQL 16 `infra_explorer` — both migrations (`InitialObjectCatalog`, `AddContainmentCycleTrigger`) applied cleanly; second run reported database up-to-date with zero duplicate rows and unchanged canonical UUIDs.
- **Backend integration & security tests:** `dotnet test backend/InfrastructureExplorer.slnx --verbosity normal` — **9/9 passed** (0 warnings, 0 errors) against live PostgreSQL 16 (`infra_explorer_test`), covering repeatable seeding, API + DB trigger containment cycles, invalid relationship endpoints, authorized cross-workspace reuse vs. denied access/edit, 3-tier classification & default-OFF sensitive projection, and startup refusal with Dev Auth in `Production`/`Staging`.
- **Frontend build & unit tests:** `cd frontend && npm run build && npm test` — TypeScript check (`tsc --noEmit`), Vite production build (`dist/`), and Vitest (`1/1 passed`) succeeded cleanly.
- **Live browser smoke test (`http://127.0.0.1:5173`):** **5/5 checks passed** — verified Architecture Mode with 0 `Healthy` labels and 0 unexpected console errors, `editor-core` (7 objects + authorized reveal/redact toggle on `SVC-AUTH-TOKEN`), `editor-payments` (2 objects with `Reused via grant` badge and ungranted objects omitted), and `viewer-core` (5 objects with `DB-LEDGER-CORE` and `+ New Object` hidden + `403` denial reverting sensitive toggle to OFF).

- **2026-12-28 (developer tooling review branch `setup/codex-skill-pack`):** Added opt-in text-only Ponytail and Unslop project adaptations with upstream attribution, preserved existing 12 roles, and documented five pending external tool installations and review gates in `docs/CODEX_SKILL_PACK.md`. Reviewed instruction text and compatibility with repository constraints; local SkillSpector scans and Codex discovery verification remain pending. No application code, milestone status, or gate changes.

## M2 verification after integrating main (`2026-12-28`)

- Merged `main` at `3a6b4d7` into the existing M2 branch. The original locked frontend built and its Vitest test passed before dependency upgrades.
- Incremental frontend verification passed for React 19.3.1, Node 26.15.1, and Vite 8.4.6 with Vitest 4.1.12. TypeScript 7.1.2 initially rejected the CSS side-effect import. Adding Vite's client declarations resolved the type error.
- The npm audit flagged high-severity `parse5` through jsdom. After upgrading jsdom to 31.3.0 and performing a clean install using the official registry, the production build and frontend test passed and npm audit returned zero advisories.
- Added PostgreSQL integration cases for clone isolation, typed enum and numeric attributes, retirement, concurrent opposite moves, stale versions, and missing or unknown identities. PostgreSQL migrations serialize concurrent parent writes and add object-type attribute schemas.
- The Windows backend baseline could not run with the installed .NET 8 SDK (`MSB4068` on the solution) and the Docker engine was stopped. The GitHub Actions workflow is configured for .NET 10 and PostgreSQL 16.16 to run the current backend tests and repeat migration and seed commands.
- Applied ASH blue to the catalog skip link and focus styling. The frontend test checks the skip-link target, named search, and sensitive-toggle state. Headless Chrome rendered the built catalog with synthetic API responses at 1280 and 390 pixels, with no horizontal overflow or console errors. Keyboard navigation reached the skip link first, and the accessibility tree exposed the named search and main landmark. Screen-reader testing remains pending.
- The first GitHub Actions run compiled against .NET 10 and started PostgreSQL 16.16. Five write tests returned HTTP 400 because enum deserialization rejected the numeric representations used by existing clients. Restored compatibility with defined numeric enum values and added validation for undefined classification values.
- The next run exposed an HTTP 500 on one of two concurrent opposite moves. The database committed only one move. The API now maps PostgreSQL contention errors wrapped by EF Core to HTTP 409.
- [GitHub Actions run 52336891510](https://github.com/khchooo/infrastructure-explorer/actions/runs/52336891510) passed at `83348f4` using .NET SDK 10.0.405, PostgreSQL 16.16, and Node.js 26.15.0. `dotnet test backend/InfrastructureExplorer.slnx --configuration Release -warnaserror` passed all 13 tests. The integration fixture rebuilt its test database from migrations. Both migration and seed CLI runs succeeded. The clean frontend install, TypeScript/Vite build, Vitest test, and npm audit passed, with zero npm vulnerabilities reported.

## M3 Architecture Builder verification (2026-12-29)

- M3 branched from the M2 merge at `bac25df`. [Draft PR #5](https://github.com/khchooo/infrastructure-explorer/pull/5) tracks verification.
- React Flow 12.12.1 and ELK.js 0.12.2 are bundled locally with the approved stack. ELK is loaded on demand for layout. The 1.45 MB raw layout chunk triggers Vite's size advisory.
- PostgreSQL stores one versioned draft per diagram and immutable release manifests. The manifest's node and edge items pin canonical UUIDs, row versions, placement coordinates, and authorized display metadata in JSONB. Sensitive fields are excluded. Historical reads reapply current authorization.
- `AC-002`, `AC-004`, `AC-008`, and `AC-009` are covered by independent-placement, removal, reload, and endpoint validation tests. `AC-011` through `AC-015` cover draft isolation, optimistic concurrency, publish replay, four-eyes approval, and retirement protection.
- `AC-016` and `AC-035` are covered by the monitor-free builder, keyboard-operable add and connect controls, and the default reduced-motion behavior. Local headless Chrome placed an object with the Space key and exercised real React Flow and ELK against synthetic responses. The 390 px viewport had no horizontal overflow. Screen-reader and large-graph load testing remain pending.
- [CI run 52485108825](https://github.com/khchooo/infrastructure-explorer/actions/runs/52485108825) passed C# and frontend quality checks, 17 backend tests on PostgreSQL 16.16, repeatable migrations and seed, the frontend build and both frontend tests, and the npm audit. Final head-commit verification is reported in the draft PR.

### Antigravity M3 handoff verification & defect remediation (2026-12-29)

- **Confirmed prior CI head:** [GitHub Actions run 52485708242](https://github.com/khchooo/infrastructure-explorer/actions/runs/52485708242) passed on `51ca6c6`.
- **Defects identified and fixed on `feature/m3-architecture-builder`:**
  - **Four-eyes stale-snapshot recovery (`AC-014`):** Previously, editing an underlying canonical object after four-eyes submission/approval caused `approve` and `publish` to reject with `409 Conflict` while `submit` also rejected because `submitted_by` remained non-null. `BuilderService` now marks stale snapshots back to `Draft` on draft read (`CanApprove = false`) and permits fresh re-submission while continuing to reject stale `approve` and `publish` requests with `409 Conflict`.
  - **Diagram creation audit (`AC-036`):** Wrapped `BuilderService.CreateAsync` in a transaction recording `CREATE_DIAGRAM` in `audit_events`.
  - **Keyboard accessibility & contrast (`NFR-07`, `AC-035`):** Added high-contrast link styling on `/` (`--accent-api` on dark navy header), added `<a class="skip-link" href="#builder-content">` and `<main id="builder-content">` on `/builder`, disambiguated the inspector edge selector label (`Selected edge` vs. `Relationship type`), synced React Flow keyboard `Enter`/`Space` node and edge selection (`onNodesChange`/`onEdgesChange`) to the right-hand inspector, and updated `<title>` across Catalog and Builder.
  - **Visual & layout fidelity (`DEC-03`):** Restored dark navy `#071020` React Flow canvas (`--xy-background-color`) and `#0d1a33` minimap tokens, replaced stacked default catalog placement with a non-overlapping grid, increased ELK layer/node spacing (`110px` / `48px`) so edge labels remain legible, aligned inspector `<dl>` metadata, styled save status with `banner banner-ok`, and reset the Create Diagram form on submit.
- **Expanded automated tests (18 backend + 2 frontend):** Added PostgreSQL 16.16 integration and security tests covering cross-workspace reuse (`editor-payments` + `GRANT-001`), ungranted placement denial, historical release revocation when a reuse grant is deactivated (`AC-026`), sensitive-field redaction and `Cache-Control: no-store` on `/draft`/`/published` (`AC-021`), unauthenticated `401` on builder routes (`AC-039`), viewer `where-used` draft isolation, `DELETE` immutability trigger enforcement, concurrent publish with identical and distinct `Idempotency-Key`s (`AC-012`/`AC-013`), and four-eyes canonical-edit invalidation recovery (`AC-014`).
- **ELK.js bundle advisory evaluation:** `elk.bundled.js` is `1,446.94 kB` minified (`448.56 kB` gzipped) and is strictly lazy-loaded via dynamic `import()` inside `autoLayout()` with zero initial-load impact on `/` or `/builder`. Comparing `elk-worker.min.js` (`476 kB` raw gzipped vs. `482 kB` raw gzipped for `elk.bundled.js`, ~1% difference) confirmed no measurable bundle reduction from swapping ELK entry points; retained lazy dynamic import without artificial Vite limit overrides.
- **100 / 300 / 500 synthetic-node benchmarks (PostgreSQL 16.16 + live Chromium browser, `.NET 10.0.115`, `Node v22.23.5`):**
  - **100 nodes / 150 edges:** API `save=40.2 ms`, `publish=40.7 ms`, `getDraft=19.2 ms`, `getPublished=30.8 ms`; browser initial render `775 ms` (within `NFR-01` ≤ 3 s target), viewport culling active (`48/100` DOM nodes), browser ELK Auto layout `2,528 ms` (Node ELK `679.6 ms` cold), `0` console errors.
  - **300 nodes / 600 edges:** API `save=77.0 ms`, `publish=67.9 ms`, `getDraft=43.5 ms`, `getPublished=43.2 ms`; browser initial render `1,251 ms`, viewport culling active (`54/300` DOM nodes), node click `525 ms`, browser ELK Auto layout `2,579 ms` (Node ELK `1,053.4 ms`), responsive with no freeze (`NFR-02`), `0` console errors.
  - **500 nodes / 1,000 edges:** API `save=72.4 ms`, `publish=114.0 ms`, `getDraft=41.6 ms`, `getPublished=69.6 ms`; browser initial render `1,818 ms`, viewport culling active (`56/500` DOM nodes), node click `2,266 ms` (noticeable ~2.3 s latency on 500-node selection; no freeze), browser ELK Auto layout `3,170 ms` (Node ELK `918.6 ms` warm), `0` console errors.
- **Live browser verification:** Verified Catalog (`/`), Builder (`/builder`), direct & four-eyes publication across `editor-core`, `admin-sec`, `viewer-core`, and `editor-payments`, canonical reuse + Where Used, keyboard `Tab` + `Enter`/`Space` node selection, high-contrast header link, dark navy canvas, non-overlapping ELK layout, and `390x844` mobile layout with zero horizontal overflow and zero application console/network errors. Formal screen-reader testing remains pending.

