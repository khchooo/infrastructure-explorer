# Infrastructure Explorer — Product Baseline & Architecture (`M1`)

This document establishes the verified `M1` product baseline, reconciles the V4 reference prototype with `docs/TECHNICAL_REQUIREMENTS.md` and `docs/MILESTONES.md`, defines the first end-to-end synthetic acceptance scenario (`E2E-M1-01`), specifies the core canonical graph and versioning model, documents the proposed architecture decisions and `M2` blockers, and enforces strict separation across the three data sources.

---

## 1. Prototype, Requirements & Milestone Reconciliation

### 1.1 Verified Audit of `reference/Infrastructure_Explorer_Concept_v4.html`

Direct inspection of `reference/Infrastructure_Explorer_Concept_v4.html` (preserved unchanged, 70,545 bytes) establishes what to retain as visual direction and what must be redesigned:

| Aspect | Observed in V4 Reference | Target Baseline Disposition |
| --- | --- | --- |
| **Visual styling & offline delivery** | Dark navy dotted canvas, 7 category-colored flow palettes (`access`, `api`, `data`, `auth`, `events`, `backup`, `monitor`), glowing curved edges, toggleable `Flow: on/off`, Presentation view toggle, **0 external CDN URLs**. | **Keep** visual language and zero-CDN self-contained asset policy (`FR-VIS-001`–`004`, `NFR-10`). |
| **Drill-down UX** | Clicking **Detailed view** opens a separate internal map; `parentSnapshot` restores `selected`, `zoom`, `panX`, `panY`, `search`, and `flowFilter` on `Back`. | **Keep** interaction & snapshot restore (`E-03`, `FR-NAV-003`, `AC-005`), but replace hardcoded 1-level `!map.parent` sub-maps with recursive canonical containment children (`BR-006`). |
| **Default status semantics** | `compute()` sets every non-failed node to **`Healthy`** and renders `Healthy · Simulated state` badges in the detail panel. | **Contradiction — Reject.** Violates `E-01`, `FR-VIS-001`, `BR-008`, and `AC-016`. Architecture Mode is default with **no default `Healthy` claim**. |
| **Object identity & reuse** | 4 fictional maps (`jira`, `banking`, `payment`, `dr`) with map-local IDs (`users` duplicated in `jira` and `dr`; generated `s0..sN` internal nodes); no cross-map reuse or provenance. | **Contradiction — Replace.** Enforce canonical `object_id` reused by reference across diagrams (`BR-001`, `BR-003`, `AC-002`). |
| **Localization (`EN`/`HY`/`RU`)** | **100% English-only** (verified: 0 Armenian Unicode chars, 0 Cyrillic chars, no locale switcher). *(Corrects an M0 note in `docs/PROJECT_BRIEF.md` that inferred EN/HY/RU cues were present in V4.)* | **Gap — Build.** Externalize UI copy from `M2`; deliver full `EN`/`HY`/`RU` catalogs and glossary in `M5` (`OQ-11`, `NFR-13`). |
| **Missing core capabilities** | No Architecture Builder, draft/publish versions, Enterprise Map, Dependency Explorer provenance, provided/consumed API catalog, Enterprise AI Agent reference product, sensitive-data toggle, server-side auth, or persistence. | **Planned across `M2`–`M8`** per `docs/MILESTONES.md`. |

### 1.2 Contradictions & Missing Information Across Baseline Docs

1. **Default `Healthy` status (V4 HTML vs. `TECHNICAL_REQUIREMENTS.md`):** Resolved in favor of Architecture Mode default (`DEC-01`, `E-01`, `FR-VIS-001`, `AC-016`).
2. **Localization timing (`TECHNICAL_REQUIREMENTS.md` `NFR-13`/`OQ-11` "English initial" vs. `PROJECT_BRIEF.md`):** Resolved by externalizing UI keys from `M2` and delivering full `EN`/`HY`/`RU` UI in `M5` as part of the initial usable release.
3. **Milestone ordering (`TECHNICAL_REQUIREMENTS.md` §16 vs. `docs/MILESTONES.md`, `OQ-21`):**
   - §16 sequenced `M1` Viewer → `M2` Persistence/Auth → `M3` Catalog/Builder → `M4` Lifecycle/Publish → `M5` Knowledge/Nav → `M6` Simulation/Presentations → `M7` Exchange/Hardening → `M8` Optional Jira/Live Status.
   - `docs/MILESTONES.md` sequences `M1` Baseline → `M2` Catalog/Relationships/Seed → `M3` Builder/Draft/Publish → `M4` Enterprise Map/Dependency Explorer/Provenance → `M5` Object Details/API Catalog/EN-HY-RU/Enterprise AI Agent → `M6` Optional Jira Assets/Debt → `M7` Optional Live Status → `M8` Access Control/Audit/Deployment/Pilot.
   - **Reconciliation guardrail:** Adopt `docs/MILESTONES.md` as the active Antigravity sequence while keeping `FR`/`BR`/`AC` traceability from `docs/TECHNICAL_REQUIREMENTS.md`, **and** bake workspace scoping, classification columns, and server-side policy middleware into `M2`–`M5` (backed by an isolated synthetic Dev Auth stub) so `M8` wires corporate SSO, full RBAC/ABAC grants, reveal expiry, and audit hardening without schema/API rewrites.
4. **Missing Information (Recorded as Open Inputs — Never Assumed):**
   - Bank corporate IdP details (Keycloak vs. Entra ID vs. ADFS), group-to-role claims, and step-up MFA rules (`OQ-04`, `OQ-05`).
   - Approved internal hosting runtime (Linux VM containers vs. OpenShift/Kubernetes), managed PostgreSQL, S3/attachment storage, AV scanner, and RPO/RTO targets (`OQ-03`, `OQ-06`, `OQ-10`).
   - Bank-approved data classification terminology and audit retention windows (`OQ-05`, `OQ-14`).
   - Publication approval policy: direct publish vs. mandatory four-eyes reviewer / segregation of duties (`OQ-02`).
   - Target Jira Assets schema, Jira Technical Debt project/workflow mapping (`OQ-07`, `OQ-16`, `OQ-17`), and monitoring platform API contract/staleness SLA (`OQ-13`).

### 1.3 Proposed Resolution of `OQ-21` — Where Simulation Belongs

**Proposal (`OQ-21`):** Confirm `docs/MILESTONES.md` (`M0`–`M8`) as the authoritative delivery sequence and place **Dependency & Failure Simulation** (`docs/TECHNICAL_REQUIREMENTS.md` §8, `FR-SIM-001`–`003`, `AC-010`, `AC-017`–`020`) in a dedicated **Post-Pilot Core Extension (`M9 — Isolated Failure Simulation & Presentation Scenarios`)** immediately following `M8` (core pilot), rather than inside `M2`–`M4`.

**Why simulation belongs after `M4`/`M5` and `M8` core:**
1. **Model prerequisites:** Safe simulation requires explicit `DependencyRule` quorum definitions (`AND`/`OR`/`k-of-n`) strictly separated from communication arrows (`FR-REL-003`, `AC-010`), immutable published releases (`M3`), and cross-diagram canonical identity (`M4`). Building simulation earlier risks repeating V4's conflation of visual arrows with failure propagation.
2. **Security prerequisite:** Evaluating dependency impact across partially restricted graphs requires approved `OQ-05` hidden-graph policy and server-side authorization (`M8`, §8.2) so simulation never leaks hidden topology.
3. **Faster initial usable value:** `M2`–`M5` + `M8` core already deliver reusable object catalog, Architecture Builder, published Enterprise Map, Dependency Explorer with upstream/downstream provenance, Object Detail + API catalog, `EN`/`HY`/`RU`, and the synthetic Enterprise AI Agent walkthrough—without blocking pilot release on `OQ-12` (dependency rule ownership and quorum governance).

---

## 2. First End-to-End Acceptance Scenario (`E2E-M1-01`)

### 2.1 Synthetic Dataset (100% Fictional — Bambuchabank)

| Entity | Stable Key | Type | Workspace / Owner | Purpose |
| --- | --- | --- | --- | --- |
| Reusable Service | `SVC-AUTH-TOKEN` | `Service` ("Identity Token Service") | `WS-BAMBUCHA-CORE` / `Identity Platform Team` | Shared OIDC token issuance & introspection service (parent: `SYS-IDENTITY-PLATFORM`). |
| Dependent App 1 | `APP-DIGITAL-BANKING` | `Application` ("Bambucha Digital Banking") | `WS-BAMBUCHA-CORE` / `Digital Channels Team` | Customer banking channel depending on `SVC-AUTH-TOKEN`. |
| Dependent App 2 | `APP-AI-AGENT` | `Application` ("Enterprise AI Agent Gateway") | `WS-BAMBUCHA-CORE` / `AI Platform Team` | Internal AI assistant gateway depending on `SVC-AUTH-TOKEN`. |
| Diagram 1 | `DIA-CHANNELS-01` | `custom` ("Digital Channels Architecture") | `WS-BAMBUCHA-CORE` / `Digital Channels Team` | Places `APP-DIGITAL-BANKING` + reuses `SVC-AUTH-TOKEN`; edge `REL-001`. |
| Diagram 2 | `DIA-AI-AGENT-01` | `custom` ("Enterprise AI Agent Architecture") | `WS-BAMBUCHA-CORE` / `AI Platform Team` | Places `APP-AI-AGENT` + reuses same `SVC-AUTH-TOKEN`; edge `REL-002`. |

### 2.2 Verifiable `Given / When / Then` Flow (`E2E-M1-01`)

1. **Step 1 — Create Canonical Objects & Typed Relationships (Draft Isolation)**
   - **Given** an authorized Editor in `WS-BAMBUCHA-CORE` with no monitoring or Jira integrations configured.
   - **When** the Editor creates `SVC-AUTH-TOKEN`, `APP-DIGITAL-BANKING`, and `APP-AI-AGENT` in the catalog; creates draft `v1` of `DIA-CHANNELS-01` placing `APP-DIGITAL-BANKING` and `SVC-AUTH-TOKEN` with directional relationship `REL-001` (`APP-DIGITAL-BANKING --[DEPENDS_ON, protocol=OIDC-HTTPS]--> SVC-AUTH-TOKEN`); and creates draft `v1` of `DIA-AI-AGENT-01` placing `APP-AI-AGENT` and **reusing** the same canonical `SVC-AUTH-TOKEN` (independent `x, y` coordinates) with `REL-002` (`APP-AI-AGENT --[DEPENDS_ON, protocol=OIDC-HTTPS]--> SVC-AUTH-TOKEN`).
   - **Then** exactly **one** canonical `object_id` exists for `SVC-AUTH-TOKEN` with two independent `DiagramNode` placements; Architecture Mode displays logical flows with zero default `Healthy` status; and **Dependency Explorer** (published-only) shows **0 published dependents** for `SVC-AUTH-TOKEN` before publication.
2. **Step 2 — Atomic Publication & Dependency Explorer Provenance Trace**
   - **Given** both `DIA-CHANNELS-01` (draft `v1`) and `DIA-AI-AGENT-01` (draft `v1`) pass validation.
   - **When** an authorized Publisher publishes `DIA-CHANNELS-01` (creating immutable release `REL-MAN-01`) and `DIA-AI-AGENT-01` (creating immutable release `REL-MAN-02`), each with an `Idempotency-Key`; then a Viewer opens **Dependency Explorer** centered on `SVC-AUTH-TOKEN` and filters **Upstream / Dependents**.
   - **Then** Dependency Explorer returns exactly two published dependents:
     - `APP-DIGITAL-BANKING` via `REL-001` (`DEPENDS_ON / OIDC-HTTPS`), sourced from **`DIA-CHANNELS-01` (`REL-MAN-01`)**.
     - `APP-AI-AGENT` via `REL-002` (`DEPENDS_ON / OIDC-HTTPS`), sourced from **`DIA-AI-AGENT-01` (`REL-MAN-02`)**.
   - Clicking each source-diagram link navigates directly to the originating published diagram highlighting the corresponding edge. Replaying either publish request with the same idempotency key returns the same release without creating duplicate releases or audit records.
3. **Step 3 — Draft Edit Isolation vs. Post-Publication Update**
   - **Given** published releases `REL-MAN-01` and `REL-MAN-02` are active.
   - **When** the Editor opens draft `v2` of `DIA-AI-AGENT-01`, edits `REL-002` (updating its relationship revision to `CALLS_API / Token-Introspect` or replacing the draft edge) and saves draft `v2` with the expected concurrency version **without publishing**.
   - **Then**:
     - The Editor sees the updated relationship in draft `v2` of `DIA-AI-AGENT-01`.
     - **Dependency Explorer** and any Viewer reading published data continue to see `APP-AI-AGENT --[DEPENDS_ON / OIDC-HTTPS]--> SVC-AUTH-TOKEN` from `DIA-AI-AGENT-01 (REL-MAN-02)` completely unchanged.
     - A concurrent stale save against draft `v2` returns `409 Conflict` without overwriting newer edits.
   - **When** the Publisher atomically publishes draft `v2` of `DIA-AI-AGENT-01` as immutable release `REL-MAN-03`.
   - **Then** Dependency Explorer updates immediately to show `APP-AI-AGENT --[CALLS_API / Token-Introspect]--> SVC-AUTH-TOKEN` with provenance **`DIA-AI-AGENT-01` (`REL-MAN-03`)**, `DIA-CHANNELS-01` (`REL-MAN-01`) remains unchanged, and `REL-MAN-02` remains intact in version history.

### 2.3 Requirements Traceability Matrix (`E2E-M1-01`)

| Scenario Step | Traced `FR` / `BR` IDs | Traced `AC` IDs | Delivery Milestone |
| --- | --- | --- | --- |
| Canonical creation, reuse across 2 diagrams, independent layouts | `FR-OBJ-002`, `FR-OBJ-004`, `FR-OBJ-006`, `BR-001`, `BR-003` | `AC-002`, `AC-008` | `M2` (catalog), `M3` (builder) |
| Typed directional relationships & endpoint validation | `FR-REL-001`, `FR-REL-002`, `FR-REL-004`, `FR-VIEW-003`, `BR-005` | `AC-009` | `M2` (model), `M3` (builder) |
| Draft isolation, atomic publish, concurrency & idempotency | `FR-VIEW-006`, `FR-VIEW-007`, `FR-VIEW-008`, `BR-004`, `NFR-04` | `AC-011`, `AC-012`, `AC-013` | `M3` (draft/publish) |
| Cross-diagram Dependency Explorer + source-diagram provenance | `FR-OBJ-006`, `FR-VIEW-010`, `FR-NAV-003`, `BR-004`, `BR-007` | `AC-011`, `AC-024`, `AC-039` | `M4` (map/explorer) |
| Architecture Mode default without monitoring/Jira | `E-01`, `FR-VIS-001`, `BR-008` | `AC-016`, `AC-035` | `M3`–`M5` |

---

## 3. Core Graph, Versioning & Provenance Model

### 3.1 Logical Entity Model (Supporting `E2E-M1-01` & `M2`–`M5`)

```mermaid
erDiagram
  WORKSPACE ||--o{ OBJECT : scopes
  OBJECT_TYPE ||--o{ OBJECT : classifies
  OBJECT ||--o{ OBJECT : "canonical_parent (acyclic)"
  OBJECT ||--o{ OBJECT_REVISION : versions
  RELATIONSHIP_TYPE ||--o{ RELATIONSHIP : classifies
  OBJECT ||--o{ RELATIONSHIP : source
  OBJECT ||--o{ RELATIONSHIP : target
  RELATIONSHIP ||--o{ RELATIONSHIP_REVISION : versions
  OBJECT ||--o{ API_CONTRACT : "provides / consumes"
  DIAGRAM ||--o{ DIAGRAM_REVISION : versions
  DIAGRAM_REVISION ||--o{ DIAGRAM_NODE : places
  OBJECT ||--o{ DIAGRAM_NODE : referenced_by
  DIAGRAM_REVISION ||--o{ DIAGRAM_EDGE : displays
  RELATIONSHIP ||--o{ DIAGRAM_EDGE : referenced_by
  RELEASE ||--o{ RELEASE_ITEM : pins
  DIAGRAM ||--o{ RELEASE : publishes
```

1. **Object Identity (`Object` + `ObjectRevision`):**
   - `Object` holds immutable `object_id` (UUID), unique `object_key` (e.g., `SVC-AUTH-TOKEN`), `object_type_id`, `workspace_id`, `parent_object_id` (nullable), `classification`, `lifecycle` (`Active` | `Retired`), `current_draft_revision_id`, `published_revision_id`, and `row_version`.
   - `ObjectRevision` holds immutable-on-publish `title`, `description`, `owner_team`, `environment`, `schema_version`, and typed `attributes` (validated JSONB). Renaming or moving never alters `object_id` (`BR-001`).
2. **Hierarchy (`parent_object_id`):**
   - Single canonical parent forming a strict acyclic forest (`BR-002`). Drives **Object Detail** (`BR-006`: authorized direct children only). Completely separate from typed relationships and presentational diagram groups.
3. **Typed Directional Relationships (`Relationship` + `RelationshipRevision`):**
   - `Relationship` holds immutable `relationship_id`, `source_object_id`, `target_object_id`, `relationship_type_id`, `workspace_id`, `lifecycle`, and `row_version`.
   - `RelationshipRevision` holds `direction_semantics`, `protocol`, `channel_or_port`, `purpose`, `criticality`, `classification`, and `review_date`. Endpoint types are validated server-side against `RelationshipType` (`FR-REL-001`, `AC-009`).
   - Direction is explicit (`source -> target`), never inferred from node coordinates. Decorative canvas lines are stored separately and never enter the relationship catalog or Dependency Explorer.
4. **Diagram Membership (`Diagram`, `DiagramRevision`, `DiagramNode`, `DiagramEdge`):**
   - `Diagram` (`diagram_id`, `workspace_id`, `kind`: `overview` | `internal` | `custom`, `subject_object_id` for `internal`, `active_published_release_id`).
   - `DiagramRevision` (`diagram_revision_id`, `revision_no`, `editorial_state`: `Draft` | `InReview` | `Published` | `Archived`, `expected_version`).
   - `DiagramNode` stores `diagram_revision_id`, `object_id`, `x`, `y`, `width`, `height`, `visual_group_id`, and optional permitted display alias — **never** duplicated canonical attributes.
   - `DiagramEdge` stores `diagram_revision_id`, `relationship_id`, `source_node_id`, `target_node_id`, and routing/style metadata; invariant `BR-005` enforces that both endpoint nodes exist in that `DiagramRevision` and match the canonical relationship endpoints.
5. **Draft & Published Versions (`Release` + `ReleaseItem`):**
   - Editors mutate `Draft` revisions freely without affecting published views.
   - Publishing runs in one database transaction: validates zero hard errors, creates an immutable `Release` (`release_id`, `diagram_id`, `published_by`, `published_at`, `idempotency_key`), writes `ReleaseItem` rows pinning exact `(object_revision_id, relationship_revision_id, diagram_revision_id)`, updates `Diagram.active_published_release_id`, and writes an `AuditEvent`. Historical releases are never mutated (`BR-004`).
6. **Relationship Provenance (Published Cross-Diagram Reads):**
   - `Enterprise Map` and `Dependency Explorer` query **only** active published `Release` manifests (filtered by current user authorization on both objects and diagrams).
   - Every returned cross-diagram edge carries an explicit provenance list:
     `{ relationship_id, relationship_revision_id, source_diagram_id, source_diagram_title, source_release_id, published_at }`.
   - If the same canonical relationship appears on two published diagrams, Dependency Explorer deduplicates the canonical edge while displaying **both** authorized source-diagram links.

### 3.2 Operation Semantics — Move, Reuse, and Remove

| Operation | Canonical Catalog Effect | Diagram / Placement Effect | Published Releases & Provenance Effect |
| --- | --- | --- | --- |
| **Canvas Move** (reposition node on diagram) | **None.** | Updates `DiagramNode(x, y)` in the active diagram **draft** only. | Published views unchanged until draft is republished. |
| **Hierarchy Move** (`parent_object_id` change) | Validates acyclic forest under lock (`AC-006`), allowed parent/child types, and scope/classification across subtree; updates `parent_object_id` + audits move. | Old parent's **draft** internal view fails validation if it still references the moved child (`AC-007`) until corrected; custom views remain valid. | Historical published snapshots remain intact (subject to current authorization); new internal-view publish requires clean validation. |
| **Reuse** (add existing object to another diagram) | **None** (zero duplication; same `object_id`; original classification & access policy preserved). Requires target view edit + source object `reuse` grant. | Inserts a new `DiagramNode` referencing `object_id` with independent coordinates in target diagram draft; adds entry to authorized Where Used. | Included in Enterprise Map / Dependency Explorer provenance only after target diagram is published. *(Contrast **Clone**: new `object_id`, safe non-sensitive attributes copied, zero grants/external IDs/secrets.)* |
| **Remove from Diagram** (delete placement or edge) | **None** (`BR-003`, `AC-004`). Canonical `Object` and `Relationship` remain intact; other diagrams are unaffected. | Deletes `DiagramNode` and its incident `DiagramEdge`s from that diagram's **draft** only. | Existing published release unchanged until republished; after republish, provenance drops that diagram's link while keeping links from other published diagrams. Canonical retirement is a separate guarded action (`FR-OBJ-006/008`, `FR-REL-005`). |

---

## 4. Proposed Architecture & Decision Summary

### 4.1 System Context & Strict Three-Source Separation

```mermaid
flowchart LR
  Browser["Internal User Browser\nReact + TypeScript + Graph UI"] -->|HTTPS / OIDC| Proxy["Bank Reverse Proxy / TLS"]
  Proxy --> API["Infrastructure Explorer Modular Monolith API\nServer-Side Auth · Projection · Transactions"]

  subgraph DS1["Data Source 1 — Explorer Authoritative (Core M2–M5)"]
    DB[("PostgreSQL\nCatalog · Relationships · Releases · Audit")]
    Files[("Protected Attachment Store\nM5 / M8")]
  end

  subgraph DS2["Data Source 2 — External Inventory & Debt (Optional M6)"]
    JiraAdapter["Read-Only Jira Assets / Debt Adapter\nFixtures First"]
    Jira[("Jira Assets / Jira TDM")]
  end

  subgraph DS3["Data Source 3 — Live Status Telemetry (Optional M7)"]
    MonAdapter["Central Read-Only Monitoring Adapter\nFixtures First · TTL · Unknown/Unmonitored"]
    Mon[("Configured Monitoring API")]
  end

  API --> IdP["Corporate SSO / OIDC\nDev Stub M2–M5 · Real M8"]
  API --> DB
  API --> Files
  API -. opt-in read-only .-> JiraAdapter
  JiraAdapter -.-> Jira
  API -. opt-in read-only .-> MonAdapter
  MonAdapter -.-> Mon
```

- **Source 1 — Explorer Architecture Catalog & Published Relationships (Core):** Authoritative system of record for canonical objects, containment, typed directional relationships, provided/consumed APIs, draft/published diagrams, and provenance. Must run with 100% core functionality when Sources 2 and 3 are disabled or offline (`AC-016`).
- **Source 2 — Jira Assets Inventory & Technical Debt Links (Optional `M6`):** Decoupled read-only adapter using explicit `(source_instance_id, external_id) -> canonical object_id` mappings (`GOV-TD-001`–`009`). Developed against synthetic fixtures first. Never silently overwrites canonical architecture relationships or published releases; source outage marks sync stale rather than resolving debt; authorization fails closed.
- **Source 3 — Live Status Monitoring Adapter (Optional `M7`):** Central read-only adapter consuming configured monitoring API responses (starting with a synthetic fixture connector) via a decoupled `object_id -> check_id` mapping table. Every reading includes `source`, `observed_at`, `fetched_at`, and `ttl_seconds`:
  - **`Unknown`** when results are expired/stale, timed out, or the monitoring API is unavailable.
  - **`Unmonitored`** when no monitoring check is mapped to the canonical object.
  - Never infers `Healthy`, never performs direct host probes/network scans/SSH, and stays OFF by default (Architecture Mode default).

### 4.2 Decision Table (Confirmed / Proposed / Open & M2 Blocker Status)

Full option analysis and trade-offs are recorded in `docs/DECISIONS.md`. Summary of decisions required before `M2` vs. later milestones:

| Area | Decision ID | Status | Recommended Option | Key Trade-Off | Blocks `M2`? |
| --- | --- | --- | --- | --- | --- |
| **Product Purpose & Core UX** | `DEC-01`–`DEC-03` | **Confirmed** | Architecture knowledge platform (Architecture Mode default), canonical reuse, scoped Object Detail, V4 dark neon visual style | Keeps monitoring/CMDB optional; rejects V4 default `Healthy` | No (Confirmed) |
| **Workspace / Tenant Scope** | `OQ-01` | **Proposed / Open** | Single internal bank org + scoped `Workspace` boundaries with explicit cross-workspace reuse grants | Simpler than multi-tenant SaaS; still enforces department/security isolation | **YES — Blocks `M2`** |
| **Canonical Hierarchy** | `OQ-08` | **Proposed / Open** | Single canonical `parent_object_id` forest (`BR-002`) + multi-diagram reuse by reference | Clean drill-down & cycle guarantees; requires business-process links to use typed relationships rather than multi-parent containment | **YES — Blocks `M2`** |
| **Application Stack** | `OQ-03a` | **Proposed / Open** | Modular monolith: **React + TypeScript (Vite)** frontend; backend **ASP.NET Core (.NET 8 LTS)** *(primary bank alignment per §11.1)* **OR** **Node.js 22 + TypeScript (Fastify)** *(faster single-language remote DX)* — human choice required | .NET fits standard enterprise bank stacks & strong typing, but needs .NET SDK install in remote VM; Node/TS shares types with React and runs out-of-the-box in the remote VM | **YES — Blocks `M2`** |
| **Primary Storage** | `OQ-03b` | **Proposed / Open** | **PostgreSQL 16+** (relational FKs, recursive CTE traversal/cycle checks, schema-validated `JSONB` custom attributes, full-text search) | Eliminates need for Neo4j/Elasticsearch in MVP; revisit specialized search/graph only if benchmarks (`NFR-03`) demand it | **YES — Blocks `M2`** |
| **Graph Library** | `OQ-03c` | **Proposed / Open** | **React Flow (`@xyflow/react`, MIT)** + **ELK.js (`elkjs`, EPL-2.0)** + custom SVG/CSS animated logical-flow edges | Native React cards match V4 UX with permissive licenses; needs viewport culling for 300+ nodes (`NFR-02`) | No *(blocks `M3` Builder)* |
| **SSO & Authorization** | `OQ-04` | **Proposed / Open** | Server-side **RBAC + Workspace Scope + Clearance** policy engine (deny-by-default) from `M2`; synthetic Dev Auth stub in `M2`–`M5`; corporate **OIDC (Keycloak / Entra ID)** in `M8` | Avoids retrofitting auth onto schema later while unblocking synthetic `M2`–`M5` delivery | **Contract YES (`M2`)**; Real IdP **No (`M8`)** |
| **Sensitivity & Redaction** | `OQ-05` | **Proposed / Open** | 3-tier classification (`Internal`, `Restricted`, `Highly Restricted`), default-OFF server DTO projection, explicit audited `reveal` grant, zero secrets stored | Prevents `R-02` client-only leaks from day one; step-up MFA & final bank label names defer to `M8` | **Schema/Projection YES (`M2`)**; Step-up **No (`M8`)** |
| **Publication Policy** | `OQ-02` / `OQ-09` | **Proposed / Open** | Immutable `Release` + `ReleaseItem` manifests; configurable direct-publish (MVP default) or reviewer approval | Strong historical fidelity & provenance without duplicating canonical objects | No *(blocks `M3` Publish)* |
| **Hosting & Attachments** | `OQ-06` / `OQ-10` | **Proposed / Open** | Docker Compose for dev/test; internal Linux container host / OpenShift behind bank TLS proxy + internal S3-compatible attachment store (post-`M2`) | Zero public internet dependency (`NFR-10`); production sizing/RPO/RTO finalized before pilot | No *(blocks `M8`; S3 before `M5`/`M8`)* |
| **Milestone Sequence & Simulation** | `OQ-21` | **Proposed / Open** | Adopt `docs/MILESTONES.md` (`M0`–`M8`); place §8 Failure Simulation in post-pilot `M9` | Delivers core catalog/map/explorer/AI Agent faster without conflating arrows with failure rules | **Recommended before `M2`** |

---

## 5. Clear Implementation Boundary for `M2`

When `M2` begins (only after human approval of the `M2`-blocking decisions above):
- **In scope for `M2`:** Approved project scaffold + CI checks (lint, typecheck, build, test), PostgreSQL schema & migrations (workspaces, object types, objects/revisions, containment hierarchy, relationship types, relationships/revisions, classification & policy foundation), isolated Dev Auth stub + server-side authorization middleware, Catalog & Relationship REST APIs, minimal Catalog UI, and a reproducible synthetic seed dataset (Bambuchabank baseline + `E2E-M1-01` entities + initial Enterprise AI Agent objects) with automated unit, DB-integration, cycle/concurrency, and negative-auth tests.
- **Strictly excluded from `M2`:** Visual Architecture Builder canvas & draft/publish workflow (`M3`), Enterprise Map & Dependency Explorer UI (`M4`), Object Detail API catalog & `EN`/`HY`/`RU` translation catalogs (`M5`), Jira Assets/debt (`M6`), Live Status (`M7`), corporate OIDC / S3 / production deployment (`M8`), and Failure Simulation (`M9`).
