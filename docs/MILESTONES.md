# Infrastructure Explorer — Milestone Plan (`M0`–`M8`)

## 1. Delivery Phases: Initial Usable Release vs. Later Integrations

To deliver usable internal architecture value quickly without blocking on external system approvals, this plan separates the **Initial Usable Release** from **Later Optional Integrations**:

- **Workspace & Baseline (`M0`–`M1`):** Agent workspace, governance rules, prototype review, product baseline, architecture decisions, and first end-to-end acceptance scenario.
- **Initial Usable Release — Core Architecture Platform (`M2`–`M5`, gated by `M8` core security/deployment readiness for any non-synthetic pilot):**
  - `M2` — Object catalog, typed relationships, and synthetic seed dataset.
  - `M3` — Architecture Builder with draft and publish workflow.
  - `M4` — Enterprise Map, Dependency Explorer, and relationship provenance.
  - `M5` — Object details, API catalog, `EN`/`HY`/`RU` UI, and Enterprise AI Agent reference product.
  - `M8` (core gate) — Access control, auditability, deployment readiness, and pilot acceptance (can ship directly after `M5` without waiting for `M6` or `M7`).
- **Later Optional Integrations (`M6`–`M7`, independent & non-blocking):**
  - `M6` — Read-only Jira Assets inventory import and technical debt links (fixture-first).
  - `M7` — Live Status from a monitoring API via central read-only adapter (fixture-first).

> **Milestone Reconciliation Note (`OQ-21`):** `docs/TECHNICAL_REQUIREMENTS.md` §16 defines an earlier Codex-oriented `M0`–`M8` ordering (where persistence/auth was `M2`, simulation was `M6`, and optional Jira/Live Status were combined in `M8`). This `docs/MILESTONES.md` adopts the product owner's revised `M0`–`M8` roadmap while preserving traceability to `FR`/`BR`/`AC` IDs from `docs/TECHNICAL_REQUIREMENTS.md` and `GOV-TD` IDs from `docs/GOVERNANCE_ROADMAP.md`. Confirm `OQ-21` in `M1` to formally supersede §16 ordering (and determine where failure simulation from §8 slots—either as an extension of `M4`/`M5` or a post-pilot milestone).

## 2. Milestone Workflow Rules

- **One branch and PR per milestone:** Never push directly to `main`. Use descriptive branches (e.g., `setup/antigravity-skills`, `milestone/m1-baseline`, `milestone/m2-catalog`).
- **Stop after the assigned milestone:** Open a draft or review PR against `main` containing scope summary, changed files, exact verification commands/results, decisions updated, and blockers. Stop so the reviewer can inspect on mobile/desktop before launching the next milestone.
- **Keep framework choices open until approved:** Do not commit to frontend/backend frameworks, database engines, SSO providers, or hosting targets until recorded as `Approved` in `docs/DECISIONS.md`.

---

## 3. Milestone Breakdown (`M0`–`M8`)

### M0 — Agent Skills, Working Rules, and Milestone Plan *(Current Milestone)*
- **Goal:** Establish the Antigravity remote development workspace, repository rules, reusable specialist skills, verified custom-agent strategy, and reconciled planning documentation without generating premature application scaffolding.
- **Dependencies:** Attached GitHub repository (`khchooo/infrastructure-explorer`) and existing starter package files.
- **Deliverables:**
  - Extended root `AGENTS.md` with product purpose, preserved invariants, named role-to-skill routing, milestone workflow, and safety/validation rules.
  - 12 reusable repository skills under `.agents/skills/<skill-name>/SKILL.md` with valid YAML frontmatter and handoff contracts.
  - Verified Antigravity Remote Agents custom-agent support record.
  - Extracted baseline specs/reference (`docs/TECHNICAL_REQUIREMENTS.md`, `docs/GOVERNANCE_ROADMAP.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md`, `reference/Infrastructure_Explorer_Concept_v4.html`) placed into documented paths cleanly.
  - `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md`, plus updated `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md`, and `README.md`.
  - Draft PR from `setup/antigravity-skills` to `main`.
- **Acceptance Checks:**
  - All 12 `SKILL.md` files pass YAML frontmatter, required-section, and size/budget validation.
  - Every cross-referenced path in `AGENTS.md`, `README.md`, `docs/*`, and `.agents/skills/*` resolves to an existing file.
  - `reference/Infrastructure_Explorer_Concept_v4.html` is byte-for-byte identical to the starter archive; zero real bank data or secrets present.
  - Default branch `main` remains untouched; draft PR opened (or exact GitHub blocker documented).
- **Exclusions:** Application source code, framework/package installation, database schemas, UI mockups, CI pipelines, and real external integrations.
- **Skills:** `project-lead` (lead), `solution-architecture`, `documentation-localization`, `security-review`, `qa-review`.

---

### M1 — Prototype Review, Product Baseline, Architecture Decisions, and First End-to-End Acceptance Scenario
- **Goal:** Audit `reference/Infrastructure_Explorer_Concept_v4.html` and `docs/TECHNICAL_REQUIREMENTS.md` into an agreed product baseline, propose/resolve blocking architecture decisions (stack, storage, auth, hosting, hierarchy, milestone sequence), and define the first verifiable end-to-end acceptance scenario.
- **Dependencies:** `M0` merged or approved.
- **Deliverables:**
  - Structured prototype review comparing `reference/Infrastructure_Explorer_Concept_v4.html` against target capabilities (what to keep, what to redesign, what is missing).
  - Proposed ADRs in `docs/DECISIONS.md` covering `OQ-01`, `OQ-02`, `OQ-03` (stack/graph library/storage), `OQ-04`/`OQ-05` (auth/sensitivity), `OQ-06` (hosting/runtime), `OQ-08`/`OQ-09` (hierarchy/publication), and `OQ-21` (milestone reconciliation + simulation placement).
  - Canonical logical data contract draft (objects, types, relationships, APIs, placements, draft/published releases, provenance).
  - First end-to-end acceptance scenario (e.g., create/reuse canonical objects → connect on a diagram → publish → inspect in Enterprise Map/Dependency Explorer → open Object Detail & verify source-diagram link) traced to `FR`/`AC` IDs.
  - Initial repeatable environment/CI plan (no production secrets or unapproved lock-in).
- **Acceptance Checks:**
  - Every blocking open decision for `M2` (`OQ-01`, `OQ-03`, `OQ-08`) has explicit options, trade-offs, and a clear human approval gate.
  - First end-to-end acceptance scenario is testable (`Given/When/Then`) using 100% synthetic data and maps to `AC-001`–`AC-016` / `AC-021`.
  - Prototype HTML remains untouched and no real bank data is introduced.
- **Exclusions:** Production database migrations, full Architecture Builder UI, real SSO wiring, Jira Assets sync, and Live Status connectors.
- **Skills:** `project-lead`, `business-analysis`, `solution-architecture`, `graph-data-model`, `security-review`, `qa-review`.

---

### M2 — Object Catalog, Typed Relationships, and Synthetic Seed Dataset *(Initial Usable Release — Core)*
- **Goal:** Implement the approved application foundation, canonical object catalog with stable IDs, typed directional relationships, containment hierarchy invariants, and a reproducible synthetic seed dataset.
- **Dependencies:** `M1` completed; human approval of `OQ-01` (workspace scope), `OQ-03` (stack/DB), and `OQ-08` (hierarchy model).
- **Deliverables:**
  - Repeatable repository scaffold, schema migrations, and CI checks (format, lint, typecheck, test).
  - Canonical Object & Object Type catalog API + minimal catalog UI (stable IDs, attributes, reuse vs. clone rules, soft retirement).
  - Typed directional relationships with endpoint-type validation and cycle-free containment hierarchy enforcement.
  - Reproducible synthetic seed dataset (Bambuchabank baseline + initial Enterprise AI Agent objects) with zero real bank data.
  - Unit, database integration, and concurrency/validation tests.
- **Acceptance Checks:**
  - Invalid object attributes, hierarchy cycles (including concurrent moves), and invalid relationship endpoints are rejected transactionally (`AC-001`, `AC-006`, `AC-009`).
  - Clone generates a new canonical ID and never copies grants, external IDs, or secrets (`AC-003`).
  - Fresh environment setup applies migrations, loads synthetic seed data cleanly, and passes all CI checks.
- **Exclusions:** Visual diagram layout editor (`M3`), cross-diagram Enterprise Map (`M4`), `EN`/`HY`/`RU` full catalog (`M5`), Jira Assets (`M6`), Live Status (`M7`), and production SSO rollout (`M8`).
- **Skills:** `graph-data-model`, `backend-api`, `frontend-graph-ux`, `devops-release`, `qa-review`, `security-review`.

---

### M3 — Architecture Builder with Draft and Publish Workflow *(Initial Usable Release — Core)*
- **Goal:** Deliver the interactive visual Architecture Builder allowing editors to create/reuse canonical objects on diagrams, connect them with typed directional relationships, arrange layouts, and publish immutable diagram versions safely.
- **Dependencies:** `M2` completed; `OQ-02` and `OQ-09` (publication/review policy) confirmed.
- **Deliverables:**
  - Visual Architecture Builder canvas (Architecture Mode default: dark-blue dotted canvas, category-colored cards, glowing logical-flow edges, keyboard add/connect, reduced-motion mode).
  - Object placement by canonical reference (reuse existing object or create new canonical object) with independent per-diagram layout coordinates.
  - Draft editing isolated from published releases; atomic publish workflow creating immutable versioned snapshots with optimistic concurrency tokens and idempotency keys.
  - Placement removal leaving canonical objects and other diagrams intact; Where Used lookup.
- **Acceptance Checks:**
  - Reusing one canonical object across two diagrams creates one canonical ID and two independent placements; removing one placement preserves the object and other diagram (`AC-002`, `AC-004`).
  - Readers continue seeing published `v1` while draft `v2` is edited; publish commits atomically (`AC-008`, `AC-011`).
  - Concurrent stale saves return explicit conflicts and retried publishes with the same idempotency key do not duplicate releases (`AC-012`, `AC-013`).
  - Full functionality works with zero monitoring setup and no default `Healthy` claims (`AC-016`, `AC-035`).
- **Exclusions:** Cross-diagram Enterprise Map / Dependency Explorer aggregation (`M4`), API catalog detail panels (`M5`), Jira sync (`M6`), and Live Status (`M7`).
- **Skills:** `frontend-graph-ux`, `backend-api`, `graph-data-model`, `qa-review`, `security-review`.

---

### M4 — Enterprise Map, Dependency Explorer, and Relationship Provenance *(Initial Usable Release — Core)*
- **Goal:** Provide cross-diagram Enterprise Map and object-centered Dependency Explorer views built strictly from published diagram versions, with upstream/downstream filtering, incremental branch expansion, and clickable links back to each relationship's originating source diagram.
- **Dependencies:** `M3` completed (published diagram versions and typed relationships available).
- **Deliverables:**
  - Published-data cross-diagram aggregation and traversal API (upstream, downstream, bounded depth, cycle-safe traversal, source diagram/release provenance per edge).
  - Enterprise Map view spanning published architecture models with search (`Ctrl+K`) and category/type filtering.
  - Dependency Explorer with object-centered focus, upstream/downstream toggle, interactive branch expansion, and provenance drawer/links opening the exact originating published diagram.
  - Authorization-aware traversal ensuring unpublished drafts and unauthorized objects/edges never appear.
- **Acceptance Checks:**
  - Draft edits never leak into Enterprise Map or Dependency Explorer until published (`AC-011`).
  - Every cross-diagram relationship displays and links to its exact originating published diagram and revision.
  - Upstream/downstream filtering and incremental branch expansion handle cyclic communication graphs safely without infinite loops (`AC-019`).
  - Removing an object's placement from one diagram updates future published provenance without corrupting unrelated diagrams.
- **Exclusions:** Full API catalog & `EN`/`HY`/`RU` localization (`M5`), Jira Assets/debt (`M6`), Live Status (`M7`), and real failure-simulation engine unless explicitly added via `OQ-21`.
- **Skills:** `graph-data-model`, `backend-api`, `frontend-graph-ux`, `qa-review`, `security-review`.

---

### M5 — Object Details, API Catalog, EN/HY/RU UI, and Enterprise AI Agent Reference Product *(Initial Usable Release — Core Complete)*
- **Goal:** Complete the core usable architecture experience with scoped Object Detail views (internal services, dependencies, provided/consumed APIs), full `EN`/`HY`/`RU` localization, and the synthetic Enterprise AI Agent reference product.
- **Dependencies:** `M4` completed; `OQ-11` (localization/terminology scope) confirmed.
- **Deliverables:**
  - Scoped Object Detail view displaying only authorized direct-child internal services on the internal diagram, separate external dependencies tab/list, and drill-back state preservation (`AC-005`).
  - API catalog linked to canonical objects (APIs provided and APIs consumed, protocols/contracts, owner metadata).
  - Complete `EN`, `HY`, and `RU` UI translation catalogs, locale switcher, and banking/architecture glossary with zero missing keys.
  - Complete synthetic **Enterprise AI Agent** reference product dataset (e.g., API gateway, orchestrator service, policy guardrail, vector/knowledge index, synthetic model gateway, audit store, provided/consumed APIs, and cross-diagram links) packaged for walkthroughs and demos.
- **Acceptance Checks:**
  - Detailed View for a selected object shows only its authorized direct children—never unrelated peers or external databases—and Back restores the prior canvas state (`AC-005`).
  - Object Detail accurately lists services, upstream/downstream dependencies, and provided/consumed APIs for the synthetic Enterprise AI Agent product.
  - Switching between `EN`, `HY`, and `RU` updates all UI chrome cleanly without layout breakage or missing keys.
  - Zero real bank data or external live dependencies exist in the reference product seed.
- **Exclusions:** Jira Assets/technical debt sync (`M6`), Live Status monitoring connectors (`M7`), and production SSO/deployment sign-off (`M8`).
- **Skills:** `frontend-graph-ux`, `backend-api`, `graph-data-model`, `documentation-localization`, `qa-review`.

---

### M6 — Read-Only Jira Assets Inventory Import and Technical Debt Links *(Optional Integration — Post-Core)*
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

### M7 — Live Status from a Monitoring API via Fixture Connector *(Optional Integration — Post-Core)*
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
- **Goal:** Harden authentication, server-side authorization, sensitive-data projection, audit logging, operational runbooks, backup/restore verification, and pilot acceptance criteria so the platform is ready for an approved internal bank pilot.
- **Dependencies:** `M5` complete (for core pilot without integrations) or `M6`–`M7` complete (if optional integrations are included in pilot scope); human approval of `OQ-01`, `OQ-04`, `OQ-05`, `OQ-06`, `OQ-10`, `OQ-14`, and `OQ-20`.
- **Deliverables:**
  - Approved SSO/OIDC authentication and server-side RBAC/ABAC authorization enforced across render, search, traversal, history, export, docs, and enabled integrations.
  - Sensitive-data toggle enforced server-side (OFF by default, zero hidden payload leakage, explicit reveal grant, transient client state clearing, safe default exports).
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
