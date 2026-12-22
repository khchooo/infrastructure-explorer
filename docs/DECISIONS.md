# Decision log — Infrastructure Explorer

Initial state: 2026-12-11. See `docs/TECHNICAL_REQUIREMENTS.md` §17 for the complete open-question register and `docs/ARCHITECTURE_BASELINE.md` for M1 rationale and diagrams. **Only items marked `Confirmed` are approved; `Proposed` and `Open` items require explicit human approval before crossing their gate.**

## 1. Confirmed Decisions

| ID | Status | Decision | Rationale / Source |
| --- | --- | --- | --- |
| `DEC-01` | **Confirmed** | Architecture knowledge & interactive map is the main purpose; Architecture Mode is default; Live Status is optional and never defaults to `Healthy`. | `docs/TECHNICAL_REQUIREMENTS.md` (`E-01`, `FR-VIS-001`, `AC-016`); supersedes V4 HTML default `Healthy` badges. |
| `DEC-02` | **Confirmed** | Visual Architecture Builder with canonical object reuse, containment hierarchy, and selected-object-only Detailed View with drill-back restoration. | `docs/TECHNICAL_REQUIREMENTS.md` (`E-03`, `E-04`, `BR-003`, `BR-006`). |
| `DEC-03` | **Confirmed** | Dark navy dotted canvas, category-colored cards, and glowing logical-flow visual language (`reference/Infrastructure_Explorer_Concept_v4.html` direction), bundled offline without public CDNs. | `docs/TECHNICAL_REQUIREMENTS.md` (`E-02`, `FR-VIS-001`–`004`, `NFR-10`). |
| `OQ-01` | **Confirmed (2026-12-22)** | One bank organization with scoped workspaces (`Workspace`) and explicit cross-workspace reuse grants (`ObjectReuseGrant`), deny by default. | Approved for `M2`; enforces department/security boundaries while allowing governed cross-workspace reuse. |
| `OQ-08` | **Confirmed (2026-12-22)** | One canonical containment parent (`parent_object_id`) per object forming an acyclic forest. Reuse objects across diagrams by reference to their canonical UUID. | Approved for `M2`; guarantees clean drill-down and cycle-free containment (`BR-002`, `BR-003`, `AC-006`). |
| `OQ-03a` | **Confirmed (2026-12-22)** | Modular monolith: **React + TypeScript (Vite)** frontend and **ASP.NET Core on .NET 10 LTS** backend. *(Explicitly supersedes the M1 `.NET 8 LTS` proposal; verified `.NET SDK 10.0.115` and `Node.js 22.23.5` preinstalled in the remote environment.)* | Approved for `M2`; adopts current .NET LTS while preserving enterprise alignment from `docs/TECHNICAL_REQUIREMENTS.md` §11.1. |
| `OQ-03b` | **Confirmed (2026-12-22)** | **PostgreSQL 16+** as the single transactional relational database (strict FKs, recursive CTE cycle checks, schema-validated `JSONB`, concurrency tokens). *(Verified PostgreSQL `16.16` locally in remote VM.)* | Approved for `M2`; eliminates premature graph/search DB complexity while enforcing relational integrity. |
| `OQ-04` (M2 scope) | **Confirmed (2026-12-22)** | Enforce server-side RBAC and workspace scope from `M2` using synthetic development identities (`Development`-only; application refuses to start with Dev Auth outside `Development`). Corporate OIDC remains in `M8`. | Approved for `M2`; embeds authorization in every API/query path from the start without blocking on bank IdP provisioning. |
| `OQ-05` (M2 scope) | **Confirmed (2026-12-22)** | Enforce three-tier classification (`Internal`, `Restricted`, `HighlyRestricted`) and default-OFF server-side DTO projection from `M2`. Step-up authentication and final bank policy labels remain in `M8`. | Approved for `M2`; prevents client-only hiding (`R-02`) from day one (`AC-021`–`AC-023`). |
| `OQ-21` | **Confirmed (2026-12-22)** | Follow the merged `docs/MILESTONES.md` delivery order (`M0`–`M8`). Failure Simulation (§8) is placed in **`M9`**, after the pilot. | Approved for `M2`; delivers core catalog, builder, Enterprise Map, Dependency Explorer provenance, and AI Agent reference before simulation. |

## 2. Remaining Proposed / Open Architecture Decisions (Post-M2 Gates)

| ID | Area | Status | Recommended Proposal | Key Trade-Offs | Required By |
| --- | --- | --- | --- | --- | --- |
| `OQ-03c` | Graph Library | **Proposed / Open** | **React Flow (`@xyflow/react`, MIT)** + **ELK.js (`elkjs`, EPL-2.0)** optional layout + custom SVG/CSS animated logical-flow edges respecting `prefers-reduced-motion`. | Native React cards match V4 UX with permissive OSS licenses; requires viewport culling above 300 nodes (`NFR-02`). | **Blocks `M3`** (Architecture Builder) |
| `OQ-02` / `OQ-09` | Publication & Review Policy | **Proposed / Open** | Immutable `Release` + `ReleaseItem` manifests pinning exact object/relationship/diagram revisions; configurable direct-publish (MVP default) or four-eyes reviewer approval (`SoD`) bound to exact revision. | Guarantees reproducible published views and source-diagram provenance without duplicating canonical objects. | **Blocks `M3`** (Draft & Publish) |
| `OQ-04` (M8 scope) | Corporate OIDC / IdP | **Proposed / Open** | Corporate **OIDC (Keycloak / Entra ID / ADFS)** replacing Dev Auth stub in `M8` (Dev Auth already blocked outside `Development`). | Requires bank IAM client registration and group-to-role claims. | **Blocks `M8`** (Pilot) |
| `OQ-05` (M8 scope) | Step-Up Reveal & Final Labels | **Proposed / Open** | Confirm final bank classification labels, reveal expiry/step-up MFA policy, and hidden-graph simulation disclosure policy. | Required before onboarding real internal infrastructure records. | **Blocks `M8`** / `M9` |
| `OQ-06` / `OQ-10` | Hosting & Attachment Storage | **Proposed / Open** | Docker Compose for local/dev/test; containerized internal deployment (Linux VM containers or internal OpenShift/K8s behind bank TLS proxy) + internal S3-compatible attachment store + AV scan hook. | Zero external CDN/cloud runtime dependency (`NFR-10`); sizing and RPO/RTO finalized before pilot. | **Blocks `M8`** (S3 before `M5`/`M8`) |
| `DEC-AGY-01` | Antigravity Role Routing | **Proposed** | Route named orchestrator/specialist roles in `AGENTS.md` to `.agents/skills/<name>/SKILL.md` instead of `.agents/agents/*.md` for cloud Remote Agents sessions. | Verified against official Antigravity docs: Remote Agents auto-load `AGENTS.md` and `.agents/skills/*`. | Active |
| `DEC-AGY-02` | Three-Source Data Separation | **Proposed** | Strictly separate (1) Explorer catalog & published relationships, (2) optional read-only Jira Assets/debt (`M6`), and (3) central read-only Live Status adapter (`M7`: `Unknown` when stale/unavailable, `Unmonitored` when unmapped). | Guarantees Architecture Mode works standalone without monitoring or CMDB dependencies (`AC-016`). | Enforced across all milestones |

## 3. Post-M2 Open Governance & Integration Questions

| ID | Status | Topic | Required By |
| --- | --- | --- | --- |
| `OQ-07` | **Open** | Canonical source-of-truth boundary & field authority for Jira Assets inventory mapping. | Before `M6` real Jira Assets connector |
| `OQ-11` | **Open** | Final `EN`/`HY`/`RU` terminology glossary and presentation export formats (PNG/SVG/JSON). | Before `M5` acceptance |
| `OQ-12` | **Open** | Dependency rule ownership, quorum semantics, and hard-cycle policy for isolated failure simulation. | Before `M9` Failure Simulation |
| `OQ-13` | **Open** | Target monitoring platform API contract, check-mapping authority, and staleness TTL thresholds. | Before `M7` real monitoring connector |
| `OQ-14` | **Open** | Retirement, access revocation, audit retention, offboarding, and historical redaction policy. | Before `M8` pilot readiness |
| `OQ-15` | **Open** | Documentation ownership and periodic architecture review cadence. | Before onboarding real internal inventory |
| `OQ-16` / `OQ-17` | **Open** | Jira-centric technical debt ownership, project/type/JQL mapping, sync cadence, and issue-level visibility enforcement (`docs/GOVERNANCE_ROADMAP.md`). | Before `M6` real Jira debt connector |
| `OQ-18` / `OQ-19` | **Open** | Planned (`TO-BE`) architecture promotion authority and business-process impact completeness rules (`docs/GOVERNANCE_ROADMAP.md`). | Post-pilot strategic roadmap |
| `OQ-20` | **Open** | Approved cloud/remote development data boundary and dependency allowlist. | Ongoing / before production approval |
| `OQ-22` | **Open** | Confirm removal of redundant root archive `Infrastructure_Explorer_Codex_Package.zip` now that baseline files are merged on `main`. | Any cleanup PR after review |
