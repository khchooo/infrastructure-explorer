# Infrastructure Explorer — Milestone Plan (`M0`–`M8` + Post-Pilot `M9`)

## 1. Delivery Phases: Initial Usable Release vs. Later Integrations & Extensions

To deliver usable internal architecture value quickly without blocking on external system approvals, this plan separates the **Initial Usable Release** from **Later Optional Integrations** and **Post-Pilot Extensions**:

- **Workspace & Baseline (`M0`–`M1`):** Agent workspace, governance rules, prototype review, verified product baseline, architecture decisions, and first end-to-end acceptance scenario (`E2E-M1-01`).
- **Initial Usable Release — Core Architecture Platform (`M2`–`M5`, gated by `M8` core security/deployment readiness for any non-synthetic pilot):**
  - `M2` — Object catalog, typed relationships, auth/classification foundation (synthetic dev auth), and synthetic seed dataset.
  - `M3` — Architecture Builder with draft and publish workflow (immutable releases).
  - `M4` — Enterprise Map, Dependency Explorer, and published relationship provenance.
  - `M5` — Object details, API catalog, `EN`/`HY`/`RU` UI, and Enterprise AI Agent reference product.
  - `M8` (core gate) — Corporate SSO/OIDC access control, sensitivity reveal policy, auditability, deployment readiness, and pilot acceptance (can ship directly after `M5` without waiting for `M6`, `M7`, or `M9`).
- **Later Optional Integrations (`M6`–`M7`, independent & non-blocking):**
  - `M6` — Read-only Jira Assets inventory import and technical debt links (fixture-first).
  - `M7` — Live Status from a monitoring API via central read-only adapter (fixture-first; `Unknown` when stale/unavailable, `Unmonitored` when unmapped).
- **Post-Pilot Core Extension (`M9`, proposed resolution of `OQ-21`):**
  - `M9` — Isolated Dependency & Failure Simulation (`docs/TECHNICAL_REQUIREMENTS.md` §8) and saved presentation scenarios, built on top of immutable releases (`M3`), cross-diagram identity (`M4`), and server-side authorization (`M8`).

> **Milestone Reconciliation (`OQ-21` — Proposed in `M1`):** `docs/TECHNICAL_REQUIREMENTS.md` §16 defined an earlier Codex-oriented ordering where Viewer was `M1`, Persistence/Auth was `M2`, Simulation was `M6`, and optional Jira/Live Status were bundled into `M8`. This plan adopts the revised `M0`–`M8` sequence while preserving `FR`/`BR`/`AC` traceability and adding two guardrails from `docs/ARCHITECTURE_BASELINE.md`: (1) workspace scope, classification columns, and server-side policy middleware are built into `M2`–`M5` (with a synthetic Dev Auth stub) so `M8` requires zero schema rewrites; (2) §8 Failure Simulation is placed in `M9` so `M2`–`M5` never conflate communication arrows with failure propagation and `OQ-12`/`OQ-05` hidden-graph rules are satisfied first. Confirm `OQ-21` before `M2`.

## 2. Milestone Workflow Rules

- **One branch and PR per milestone:** Never push directly to `main`. Use descriptive branches (e.g., `setup/antigravity-skills`, `milestone/m1-baseline`, `milestone/m2-catalog`).
- **Stop after the assigned milestone:** Open a draft or review PR against `main` containing scope summary, changed files, exact verification commands/results, decisions updated, and blockers. Stop so the reviewer can inspect on mobile/desktop before launching the next milestone.
- **Keep framework choices open until approved:** Do not commit to frontend/backend frameworks, database engines, SSO providers, or hosting targets until recorded as `Confirmed` in `docs/DECISIONS.md`.

---

## 3. Milestone Breakdown (`M0`–`M9`)

### M0 — Agent Skills, Working Rules, and Milestone Plan *(Completed — Merged on `main`)*
- **Goal:** Establish the Antigravity remote development workspace, repository rules, reusable specialist skills, verified custom-agent strategy, and reconciled planning documentation without generating premature application scaffolding.
- **Dependencies:** Attached GitHub repository (`khchooo/infrastructure-explorer`) and existing starter package files.
- **Deliverables:**
  - Extended root `AGENTS.md` with product purpose, preserved invariants, named role-to-skill routing, milestone workflow, and safety/validation rules.
  - 12 reusable repository skills under `.agents/skills/<skill-name>/SKILL.md` with valid YAML frontmatter and handoff contracts.
  - Verified Antigravity Remote Agents custom-agent support record.
  - Extracted baseline specs/reference (`docs/TECHNICAL_REQUIREMENTS.md`, `docs/GOVERNANCE_ROADMAP.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md`, `reference/Infrastructure_Explorer_Concept_v4.html`) placed into documented paths cleanly.
  - `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md`, plus updated `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md`, and `README.md`.
- **Acceptance Checks:** Frontmatter, cross-reference, budget, prototype checksum, and synthetic-data validation passed; merged to `main` via PR #1 (`802e01e`).
- **Exclusions:** Application source code, framework/package installation, database schemas, UI mockups, CI pipelines, and real external integrations.
- **Skills:** `project-lead` (lead), `solution-architecture`, `documentation-localization`, `security-review`, `qa-review`.

---

### M1 — Prototype Review, Product Baseline, Architecture Decisions, and First End-to-End Acceptance Scenario *(Completed)*
- **Goal:** Audit `reference/Infrastructure_Explorer_Concept_v4.html` and `docs/TECHNICAL_REQUIREMENTS.md` into a verified product baseline, resolve `OQ-21` (including simulation placement), propose concrete architecture decisions with clear `M2` blockers, and define the first end-to-end synthetic acceptance scenario (`E2E-M1-01`).
- **Dependencies:** `M0` merged on `main` (`802e01e`).
- **Deliverables:**
  - `docs/ARCHITECTURE_BASELINE.md`: verified V4 prototype audit, requirements/milestone reconciliation, `OQ-21` simulation placement rationale, synthetic acceptance scenario `E2E-M1-01` (reusable service + 2 dependent apps across 2 diagrams, publish, Dependency Explorer provenance trace, draft edit isolation vs. post-publish update), core graph/versioning/provenance model (including move/reuse/remove semantics), strict three-source separation, and `M2` implementation boundary.
  - Updated `docs/DECISIONS.md` with `Confirmed` / `Proposed` / `Open` decisions, trade-offs, and explicit `Blocks M2?` flags (`OQ-01`, `OQ-03a/b/c`, `OQ-04`, `OQ-05`, `OQ-06`, `OQ-08`, `OQ-02/09`, `OQ-10`, `OQ-21`).
  - Updated `docs/MILESTONES.md` and `docs/IMPLEMENTATION_STATUS.md`.
- **Acceptance Checks:**
  - Every `M2`-blocking decision has an explicit recommendation, trade-offs, and human approval gate.
  - `E2E-M1-01` is 100% synthetic and traced to `FR`/`BR`/`AC` IDs (`AC-002`, `AC-008`, `AC-009`, `AC-011`–`AC-013`, `AC-016`, `AC-024`, `AC-039`).
  - Cross-references resolve cleanly; `reference/Infrastructure_Explorer_Concept_v4.html` and `Infrastructure_Explorer_Codex_Package.zip` remain untouched; no application scaffolding created.
- **Exclusions:** Application scaffolding, package installation, database migrations, UI code, real SSO wiring, Jira Assets sync, and Live Status connectors.
- **Skills:** `project-lead`, `business-analysis`, `solution-architecture`, `graph-data-model`, `security-review`, `qa-review`.

---

### M2 — Object Catalog, Typed Relationships, and Synthetic Seed Dataset *(Completed in PR #3)*
- **Goal:** Implement the approved application foundation, canonical object catalog with stable IDs, typed directional relationships, containment hierarchy invariants, server-side authorization/classification foundation (with synthetic dev auth), and a reproducible synthetic seed dataset.
- **Dependencies:** `M1` reviewed & merged; human approval of `M2`-blocking decisions in `docs/DECISIONS.md`: `OQ-01` (workspace scope), `OQ-08` (single canonical parent), `OQ-03a` (backend + frontend stack), `OQ-03b` (PostgreSQL), `OQ-04` (authorization contract), and `OQ-05` (classification & default-OFF DTO projection); plus recommended confirmation of `OQ-21`.
- **Deliverables:**
  - Repeatable repository scaffold, PostgreSQL migrations, and CI checks (format, lint, typecheck, test).
  - Server-side authorization & default-OFF sensitivity projection middleware (backed by isolated `Development`-only synthetic auth stub) and externalized UI string foundation.
  - Canonical Object & Object Type catalog API + minimal catalog UI (stable UUID + human key, validated attributes, reuse vs. clone rules, soft retirement).
  - Typed directional relationships with endpoint-type validation and cycle-free containment hierarchy enforcement under transactions.
  - Reproducible synthetic seed dataset (Bambuchabank baseline + `E2E-M1-01` entities + initial Enterprise AI Agent objects) with zero real bank data.
  - Unit, database integration, concurrency/cycle, and negative authorization tests.
- **Acceptance Checks:**
  - Invalid object attributes, hierarchy cycles (including concurrent moves), and invalid relationship endpoints are rejected transactionally (`AC-001`, `AC-006`, `AC-009`).
  - Clone generates a new canonical ID and never copies grants, external IDs, or secrets (`AC-003`).
  - Restricted fields are omitted from default API responses (`AC-021`, `AC-039`).
  - Fresh environment setup applies migrations, loads synthetic seed data cleanly, and passes all CI checks.
- **Exclusions:** Visual diagram layout editor (`M3`), cross-diagram Enterprise Map (`M4`), `EN`/`HY`/`RU` full catalog (`M5`), Jira Assets (`M6`), Live Status (`M7`), corporate OIDC rollout (`M8`), and Failure Simulation (`M9`).
- **Skills:** `graph-data-model`, `backend-api`, `frontend-graph-ux`, `devops-release`, `qa-review`, `security-review`.

---

### M3 — Architecture Builder with Draft and Publish Workflow *(Completed in PR #5)*
- **Goal:** Deliver the interactive visual Architecture Builder allowing editors to create/reuse canonical objects on diagrams, connect them with typed directional relationships, arrange layouts, and publish immutable diagram versions safely.
- **Dependencies:** `M2` completed; `OQ-03c` (graph library) and `OQ-02`/`OQ-09` (publication/review policy) confirmed.
- **Deliverables:**
  - Visual Architecture Builder canvas (Architecture Mode default: dark-blue dotted canvas, category-colored cards, glowing logical-flow edges, keyboard add/connect, reduced-motion mode).
  - Object placement by canonical reference (reuse existing object or create new canonical object) with independent per-diagram layout coordinates.
  - Draft editing isolated from published releases; atomic publish workflow creating immutable `Release` + `ReleaseItem` snapshots with optimistic concurrency tokens and idempotency keys.
  - Placement removal leaving canonical objects and other diagrams intact; Where Used lookup.
- **Acceptance Checks:**
  - Reusing one canonical object across two diagrams creates one canonical ID and two independent placements; removing one placement preserves the object and other diagram (`AC-002`, `AC-004`).
  - Readers continue seeing published `v1` while draft `v2` is edited; publish commits atomically (`AC-008`, `AC-011`).
  - Concurrent stale saves return explicit conflicts and retried publishes with the same idempotency key do not duplicate releases (`AC-012`, `AC-013`).
  - Full functionality works with zero monitoring setup and no default `Healthy` claims (`AC-016`, `AC-035`).
- **Exclusions:** Cross-diagram Enterprise Map / Dependency Explorer aggregation (`M4`), API catalog detail panels (`M5`), Jira sync (`M6`), Live Status (`M7`), and Failure Simulation (`M9`).
- **Skills:** `frontend-graph-ux`, `backend-api`, `graph-data-model`, `qa-review`, `security-review`.

---

### M4 — Enterprise Map, Dependency Explorer, and Relationship Provenance *(Completed in PR #6)*
- **Goal:** Provide cross-diagram Enterprise Map and object-centered Dependency Explorer views built strictly from published diagram releases, with upstream/downstream filtering, incremental branch expansion, and clickable links back to each relationship's originating published diagram.
- **Dependencies:** `M3` completed (published diagram releases and typed relationships available).
- **Deliverables:**
  - Published-data cross-diagram aggregation and traversal API (upstream, downstream, bounded depth, cycle-safe traversal, source diagram/release provenance per edge).
  - Enterprise Map view spanning published architecture models with search (`Ctrl+K`) and category/type filtering.
  - Dependency Explorer with object-centered focus, upstream/downstream toggle, incremental branch expansion, and provenance drawer/links opening the exact originating published diagram.
  - Automated end-to-end execution of `E2E-M1-01` (draft isolation, published provenance trace across two diagrams, post-publish update).
  - Authorization-aware traversal ensuring unpublished drafts and unauthorized objects/edges never appear.
- **Acceptance Checks:**
  - `E2E-M1-01` passes end-to-end: draft edits never leak into Dependency Explorer until published (`AC-011`), and every cross-diagram relationship links to its exact originating published diagram and release.
  - Upstream/downstream filtering and incremental branch expansion handle cyclic communication graphs safely without infinite loops (`AC-019`).
  - Unauthorized objects/edges/counts are omitted server-side (`AC-024`, `AC-039`).
- **Exclusions:** Full API catalog & `EN`/`HY`/`RU` localization (`M5`), Jira Assets/debt (`M6`), Live Status (`M7`), and Failure Simulation (`M9`).
- **Skills:** `graph-data-model`, `backend-api`, `frontend-graph-ux`, `qa-review`, `security-review`.

---

### M5 — Object Details, API Catalog, EN/HY/RU UI, and Enterprise AI Agent Reference Product *(Completed in PR #7)*
- **Goal:** Complete the core usable architecture experience with scoped Object Detail views (internal services, dependencies, provided/consumed APIs), full `EN`/`HY`/`RU` localization (built from scratch since V4 HTML is verified 100% English-only), and the synthetic Enterprise AI Agent reference product.
- **Dependencies:** `M4` completed; `OQ-11` (localization/terminology scope) confirmed.
- **Deliverables:**
  - Scoped Object Detail view displaying only authorized direct-child internal services on the internal diagram, separate external dependencies tab/list, recursive drill-down, and drill-back state preservation (`AC-005`).
  - API catalog linked to canonical objects (APIs provided and APIs consumed, protocols/contracts, owner metadata).
  - Complete `EN`, `HY`, and `RU` UI translation catalogs, locale switcher, and banking/architecture glossary with zero missing keys.
  - Complete synthetic **Enterprise AI Agent** reference product dataset (API gateway, orchestrator service, policy guardrail, vector/knowledge index, synthetic model gateway, audit store, provided/consumed APIs, and cross-diagram links) packaged for walkthroughs and demos.
- **Acceptance Checks:**
  - Detailed View for a selected object shows only its authorized direct children—never unrelated peers or external databases—and Back restores the prior canvas state (`AC-005`).
  - Object Detail accurately lists services, upstream/downstream dependencies, and provided/consumed APIs for the synthetic Enterprise AI Agent product.
  - Switching between `EN`, `HY`, and `RU` updates all UI chrome cleanly without layout breakage or missing keys.
  - Zero real bank data or external live dependencies exist in the reference product seed.
- **Exclusions:** Jira Assets/technical debt sync (`M6`), Live Status monitoring connectors (`M7`), corporate OIDC/deployment sign-off (`M8`), and Failure Simulation (`M9`).
- **Skills:** `frontend-graph-ux`, `backend-api`, `graph-data-model`, `documentation-localization`, `qa-review`.

---

### M5B — Unified ASH Shell, Light/Dark Theme, Topology Zones & 7-Domain Synthetic Portfolio *(Completed in PR #8)*
- **Goal:** Deliver the unified ASH Corporate Light + Dark design system, 248 px collapsible workspace shell, Global Search (`Ctrl+K`), portfolio overview, 12-category browse view, design tool tabs, presentation zones, undo/redo, orthogonal edges with traffic-flow filters, accordion Object Details inspector, and 7-domain synthetic portfolio backed by real PostgreSQL and server-side RBAC.
- **Dependencies:** `M5` merged in PR #7 (`fe83b4b`) and owner-approved `DEC-03` dual-theme update.
- **Deliverables:**
  - Offline ASH Light (default) + Dark theme (`ash-theme.css`, `theme.tsx`) and unified `AppShell` across all views (`/` Overview, `/architecture`, `/enterprise-map`, `/browse`, `/object-detail`, `/builder`, `/catalog`, `/design-tools`).
  - Server-authorized `GET /api/v1/portfolio/overview` and `GET /api/v1/search` (`PortfolioService`), plus validated optional `BuilderZone` presentation containers on diagram drafts/releases.
  - 7-domain idempotent synthetic portfolio seed (`Digital Channels`, `Enterprise AI Agent`, `Payments Switching`, `Core Ledger`, `Enterprise Identity & Access`, `Data Center & DR`, `Jira Data Center`).
- **Exclusions:** Jira Assets/technical debt & governance records (`M6`), Live Status adapter (`M7`), corporate OIDC/Admin audit UI (`M8`), and Failure Simulation/Presentation Builder (`M9`).

---

### M5C — Professional Graph UX & Reference Site Parity *(Completed in PR #9)*
- **Goal:** Replace inconsistent per-view graphs with a unified React Flow visualization engine matching the live reference site's interactive flow animations, dimming filters, read-only published view, slide-over Object Details drawer, multilevel drill-down with full state restoration, Domain-to-Shared-Object Enterprise Map, dedicated Dependency Explorer, streamlined Builder, and expanded 7-domain multilevel synthetic portfolio while preserving all enterprise backend invariants.
- **Dependencies:** `M5B` merged in PR #8 (`276c828`).
- **Deliverables:**
  - `docs/UX_PARITY_MATRIX.md` documenting side-by-side live reference vs. M5B differences, priorities, corrections, and acceptance tests (`PM-01`–`PM-14`).
  - Unified `frontend/src/graph/` engine (`TopologyCanvas`, `TopologyNode`, `LogicalFlowEdge`, `TopologyZone`, `TopologyToolbar`, `FlowLegend`, `ObjectInspector`, `TopologyIcons`, `DomainMapBoard`, `navigationState`) with SVG `<animateMotion>` moving particles (`2.8s`–`3.3s` cycle), intelligent traffic-flow dimming (preserving edges and layout), local SVG icons, `Find on diagram` centering, `prefers-reduced-motion`, and automatic dense-graph simplification (`>150` edges).
  - Dedicated read-only Published Architecture View (`/diagram`), fixed `Edit diagram` draft routing (`/builder?diagram=<id>&mode=draft`), dedicated Dependency Explorer (`/dependency-explorer`) with provenance table, Domain-to-Shared-Object Enterprise Map (`GET /api/v1/enterprise-map/domains`), streamlined modal Architecture Builder with 1-drag = 1-Undo/Redo and zone-respecting ELK layout, and full `EN`/`HY`/`RU` localization.
  - Expanded idempotent 7-domain synthetic portfolio (`M5cExpandedPortfolioSeed`) published via immutable `v2` releases (preserving `v1`), including 4-level Jira Data Center and 3-level Enterprise AI Agent GPU/hardware drill-down.
- **Exclusions:** Jira Assets/technical debt & governance records (`M6`), Live Status monitoring (`M7`), corporate OIDC/Admin (`M8`), and Failure Simulation/Presentation Builder (`M9`).

---

### M6 — Read-Only Jira Assets Inventory Import and Technical Debt Links *(Completed in PR #10, Fixture-First)*
- **Goal:** Add optional, read-only Jira Assets inventory mapping and Jira technical debt issue links, developed and verified first using synthetic fixtures while keeping external records strictly separated from canonical architecture relationships.
- **Dependencies:** `M2`–`M5` core catalog/detail views; `OQ-07`, `OQ-16`, and `OQ-17` confirmed before connecting any real Jira instance.
- **Deliverables:**
  - Read-only Jira Assets fixture connector, external-ID-to-canonical-ID mapping table, dry-run validation, conflict/unmapped reporting, and idempotent sync metadata (`last_successful_sync`, stale state).
  - Read-only Jira technical debt issue links (`GOV-TD-001`–`GOV-TD-009` baseline using synthetic fixtures) keyed by stable Jira instance + issue ID, with deduplicated Where Used/object views and optional diagram overlay toggle.
  - Fail-closed permission scoping for cached/linked Jira metadata and graceful degradation when Jira is disabled or unreachable.
- **Acceptance Checks:**
  - Jira issue/asset key renames do not create duplicate links; unmapped items are flagged explicitly (`GOV-TD-001`, `GOV-TD-002`).
  - Importing Jira Assets never silently overwrites authoritative Explorer architecture relationships or published diagrams.
  - Source outage preserves prior records marked stale rather than marking debt resolved (`GOV-TD-008`).
  - Disabling the integration leaves core `M2`–`M5` workflows unaffected; zero real Jira credentials or exports exist in git.
- **Exclusions:** Bidirectional Jira writes (`GOV-TD-010`), duplicated editable debt lifecycle in Explorer, and Live Status monitoring (`M7`).
- **Skills:** `integrations`, `backend-api`, `graph-data-model`, `frontend-graph-ux`, `security-review`, `qa-review`.

---

### M7 — Live Status from a Monitoring API via Fixture Connector *(Optional Integration — Draft for Review, Fixture-First)*
- **Goal:** Introduce an opt-in, central read-only Live Status adapter that consumes configured monitoring API results (starting with a synthetic fixture connector) and surfaces timestamped normalized statuses with explicit `Unknown` and `Unmonitored` states.
- **Dependencies:** `M4`–`M5` map/detail views; `OQ-13` confirmed before connecting any real monitoring API.
- **Deliverables:**
  - Central read-only monitoring adapter interface + synthetic fixture monitoring connector.
  - Decoupled object-to-check mapping registry and status normalizer with `observed_at` / `fetched_at` timestamps and configurable staleness TTLs.
  - Explicit state semantics: configured operational states when fresh, **`Unknown`** when stale/timed-out/unavailable, and **`Unmonitored`** when no check is mapped.
  - Opt-in Live Status UI toggle (OFF by default; Architecture Mode remains default) with clear timestamp and freshness indicators.
- **Acceptance Checks:**
  - Architecture Mode remains default and fully operational when Live Status is disabled or the adapter fails (`AC-016`).
  - Expired/stale monitoring payloads transition deterministically to `Unknown`; unmapped objects display `Unmonitored`; `Healthy` is never inferred by default.
  - Live Status respects server-side object authorization and never performs direct network probes, SSH, or remediation.
- **Exclusions:** Active network discovery/scanning, alerting/incident management, log/metric storage, and direct production monitoring credentials in remote dev.
- **Skills:** `live-status`, `backend-api`, `frontend-graph-ux`, `security-review`, `qa-review`.

---

### M8 — Access Control, Audit, Deployment Readiness, and Pilot Acceptance *(Pilot & Production Gate)*
- **Goal:** Wire corporate SSO/OIDC, harden server-side authorization and sensitive-data reveal controls, verify immutable audit logging, operational runbooks, backup/restore, and pilot acceptance criteria so the platform is ready for an approved internal bank pilot.
- **Dependencies:** `M5` complete (for core pilot without integrations) or `M6`–`M7` complete (if optional integrations are included in pilot scope); human approval of `OQ-04` (corporate IdP), `OQ-05` (reveal/step-up policy), `OQ-06` (hosting/sizing/RPO-RTO), `OQ-10` (attachment storage/scanner), `OQ-14` (retention/revocation), and `OQ-20`.
- **Deliverables:**
  - Corporate SSO/OIDC authentication replacing dev auth stub (dev auth impossible to enable in production) and full RBAC/ABAC authorization enforced across render, search, traversal, history, export, docs, and enabled integrations.
  - Sensitive-data toggle enforced server-side (OFF by default, zero hidden payload leakage, explicit reveal grant + expiry, transient client state clearing, safe default exports).
  - Immutable audit log for object/diagram mutations, publishes, sensitive reveals, and exports without recording secrets (`AC-036`).
  - Security & QA verification suite (`AC-021`–`AC-029`, `AC-036`–`AC-039`), isolated synthetic backup/restore smoke test (`AC-037`), dependency/license report, and operational deployment runbook (`RUNBOOK.md`).
  - Pilot UAT acceptance checklist for human go/no-go review.
- **Acceptance Checks:**
  - Direct API, search, export, and historical-revision calls by unauthorized or revoked users never disclose restricted objects, edges, fields, or counts (`AC-021`–`AC-027`, `AC-039`).
  - Malicious HTML/SVG/URL inputs are sanitized/rejected (`AC-029`); audit events capture actor, action, revision, and outcome without secret leakage (`AC-036`).
  - Isolated backup/restore smoke test restores records, manifests, and audit integrity cleanly (`AC-037`).
  - Zero unresolved `Critical`/`High` security findings; formal human InfoSec/architecture/operations go/no-go recorded.
- **Exclusions:** Unapproved autonomous production deployment or connecting real bank credentials/data inside remote development environments.
- **Skills:** `security-review`, `devops-release`, `backend-api`, `qa-review`, `documentation-localization`, `project-lead`.

---

### M9 — Isolated Failure Simulation & Presentation Scenarios *(Post-Pilot Core Extension — Proposed `OQ-21`)*
- **Goal:** Deliver deterministic, isolated failure simulation over explicit `DependencyRule` quorum definitions (`AND`/`OR`/`k-of-n`) and saved presentation scenarios without contacting real infrastructure or altering canonical state.
- **Dependencies:** `M4` (published cross-diagram identity), `M8` (server-side authorization & hidden-graph policy `OQ-05`), and approval of `OQ-12` (dependency rule ownership and hard-cycle policy).
- **Deliverables:**
  - `DependencyRule` schema, validator (acyclic hard dependency rules while allowing cyclic communication graphs, `AC-019`), and rule designer UI.
  - Server-side deterministic simulation engine evaluating assumed failures against pinned releases with explicit `Unavailable`, `Redundancy Degraded`, `Optional Degraded`, and `Unknown` outcomes (never inferring propagation from visual arrow direction or containment, `AC-010`, `AC-017`–`AC-020`).
  - Saved scenarios and fullscreen presenter mode with pinned releases and default-OFF sensitive mode (`AC-034`).
- **Acceptance Checks:**
  - Communication arrow without explicit dependency rule produces zero failure propagation (`AC-010`).
  - Redundant two-node quorum and unknown-provider cases match §8 rules; `Unknown` is never shown as healthy (`AC-017`–`AC-020`).
  - Hidden/unauthorized dependencies never leak counts or paths; reset restores Architecture Mode without writing canonical state.
- **Exclusions:** Real failover execution, live telemetry probing, or unapproved automated remediation.
- **Skills:** `graph-data-model`, `backend-api`, `frontend-graph-ux`, `security-review`, `qa-review`.
