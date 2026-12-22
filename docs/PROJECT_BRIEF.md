# Infrastructure Explorer — Project Brief

## 1. Product Summary

**Infrastructure Explorer** is an internal bank infrastructure catalog, architecture knowledge platform, and interactive architecture map. It serves **IT Operations, architects, application owners, security reviewers, and management**.

It is **not** a monitoring system, network discovery scanner, CMDB replacement, or operational remediation tool. Architecture Mode is the default view, where animated flows illustrate modeled logical relationships rather than measured traffic or implied service health.

### Core Capabilities

1. **Reusable Object Catalog:** Infrastructure and application objects with stable canonical identifiers reused across diagrams by reference (reuse ≠ clone; removing a placement does not delete canonical facts).
2. **Architecture Builder:** Visual editor for arranging canonical objects and creating typed, directional relationships with draft and published diagram versions.
3. **Enterprise Map & Dependency Explorer:** Cross-diagram exploration with object-centered focus, upstream/downstream filtering, incremental branch expansion, and clickable provenance links back to the originating published diagram.
4. **Object Detail View:** Scoped view of a selected object showing its authorized internal direct-child services, external dependencies, and APIs it provides or consumes, with preserved drill-back navigation.
5. **Draft & Published Lifecycle:** Draft editing stays isolated from published releases; cross-diagram views (`Enterprise Map`, `Dependency Explorer`) read published data only and retain the source diagram and release provenance of every relationship.
6. **Multilingual UI (`EN` / `HY` / `RU`):** Consistent English, Armenian, and Russian interface copy and architecture terminology.
7. **Enterprise AI Agent Reference Product:** A 100% synthetic multi-tier reference product demonstrating objects, services, dependencies, APIs, and cross-diagram views without any real bank data.
8. **Optional Read-Only Integrations (Post-Core):**
   - **Jira Assets & Technical Debt (`M6`):** Read-only inventory import mapping and Jira technical debt issue links, built on synthetic fixtures first.
   - **Live Status (`M7`):** Central read-only monitoring adapter consuming configured monitoring API results with timestamps, `Unknown` (stale/unavailable), and `Unmonitored` (no check mapped).

## 2. Repository Audit and Baseline Reconciliation

Inspection of `khchooo/infrastructure-explorer` on default branch `main` (commit `e775ac1`, clean working tree) during `M0` established the following baseline:

### Existing Assets Verified
- `AGENTS.md`, `README.md`, `CODEX_FIRST_TASK.md` — Codex Cloud v1.1 starter guidance at repository root.
- `Infrastructure_Explorer_Codex_Package.zip` — Contained the unextracted specification and prototype bundle. In `M0`, the missing documented files were extracted verbatim into their documented paths while preserving the archive untouched:
  - `docs/TECHNICAL_REQUIREMENTS.md` (v1.0 baseline, 847 lines, `FR`/`BR`/`AC-001`–`AC-040`, §16 milestone baseline, §17 open questions `OQ-01`–`OQ-15`).
  - `docs/GOVERNANCE_ROADMAP.md` (v1.1 proposed governance extension, `GOV-TD-001`–`GOV-TD-011`, `OQ-16`–`OQ-20`).
  - `docs/DECISIONS.md` and `docs/IMPLEMENTATION_STATUS.md`.
  - `reference/Infrastructure_Explorer_Concept_v4.html` — Standalone visual reference (70.5 KB, preserved byte-for-byte unchanged).
- `docs` (1-byte empty newline file on `main`) — Replaced on the `M0` branch with the `docs/` directory so documented paths work cleanly.

### Prototype Findings vs. Missing Material
- **Present in `reference/Infrastructure_Explorer_Concept_v4.html`:** Dark-blue dotted canvas, category-colored cards, glowing logical-flow animations, interactive navigation, 4 fictional sample systems (Jira Data Center, Digital Banking, Payment Processing, Data Center & DR), and initial `EN`/`HY`/`RU` text cues.
- **Absent from the repository (recorded as missing material / upcoming milestone scope):**
  - Application source code (`frontend/`, `backend/`), package manifests, automated tests, and CI workflows.
  - The **Enterprise AI Agent** synthetic reference product dataset.
  - Explicit **API catalog** (provided/consumed APIs per object) and **Enterprise Map / Dependency Explorer** cross-diagram provenance model.
  - Normalized persistent storage, server-side authorization, sensitive-data projection, and audit trail.
  - Synthetic fixtures for Jira Assets, technical debt links, and monitoring API Live Status.

### Proposed Defaults Marked as Assumptions (Not Yet Approved)
Until explicitly approved in `docs/DECISIONS.md`, treat the following proposed defaults as **Assumptions** only:
- **Architecture style:** Simple modular monolith (`docs/TECHNICAL_REQUIREMENTS.md` §11.1).
- **Proposed stack (open — not locked in `M0`):** React + TypeScript frontend with an approved graph library, .NET API (or approved equivalent backend), PostgreSQL database, approved corporate SSO/OIDC, and protected file storage (`OQ-03`).
- **Tenancy & hierarchy:** Single internal bank organization with scoped workspaces (`OQ-01`) and one canonical containment parent per object with cross-view reuse by reference (`OQ-08`).
- **Debt ownership:** Jira-centric read-only technical debt mapping rather than a duplicated editable debt workflow (`OQ-16`).

## 3. Data-Source Separation Model

Infrastructure Explorer enforces strict boundaries between three separate data sources:

| Data Source | Authority | Behavior & Isolation Rules |
| --- | --- | --- |
| **1. Architecture Catalog & Relationships** | Infrastructure Explorer | Canonical object IDs, containment hierarchy, typed directional relationships, API catalog, draft/published diagrams, and source-diagram provenance. Works standalone with zero external dependencies. |
| **2. External Inventory & Technical Debt** | External CMDB / Jira Assets / Jira (optional) | Read-only ingestion via explicit external-ID-to-canonical-ID mappings. Never silently overwrites canonical architecture relationships or diagrams. Developed against synthetic fixtures first. |
| **3. Live Status Telemetry** | External Monitoring Platform API (optional) | Central read-only adapter consuming configured monitoring API responses (starting with a fixture connector). Never scans networks, probes hosts, or executes remediation. Normalizes states with explicit timestamps: **`Unknown`** when stale/unavailable, **`Unmonitored`** when no check is mapped. Disabled by default; never implies `Healthy`. |

## 4. Antigravity Remote Workspace and Native Custom Agent Verification

Because development is operated from Antigravity Mobile (Android) through this GitHub-connected Remote Agents project, `M0` verified official Antigravity customization capabilities (`antigravity.google/docs/subagents`, `antigravity.google/docs/remote-agents`, `antigravity.google/docs/learn/how-agents-work`, `antigravity.google/docs/customization-discovery`, `antigravity.google/docs/skills`) and the active remote runtime:

- **Repository skills (`.agents/skills/<name>/SKILL.md`):** Supported and auto-loaded in Antigravity Remote Agents, App, CLI, and Mobile. All 12 project skills are installed here.
- **Repository rules (`AGENTS.md`):** Supported and auto-loaded in Antigravity Remote Agents.
- **Repository custom agents (`.agents/agents/<name>.md`):** Official format exists for **Antigravity App, Antigravity CLI, IDE extensions, and paired Remote Control hosts**, but is **not** documented as auto-loaded in cloud **Remote Agents** sessions, and no native workspace custom agents were registered in this remote session (only built-in `self`, `research`, `browser`, `teamwork` plus runtime-only `define_subagent`).
- **Adopted M0 pattern:** Root `AGENTS.md` defines the **Orchestrator** and all 11 **Specialist Roles** with direct routing to the 12 skills under `.agents/skills/`, ensuring predictable execution from mobile Remote Agents sessions without relying on unavailable native agent loading.

## 5. Open Decisions and Key Dependencies

The following decisions must be resolved in `docs/DECISIONS.md` before crossing their respective milestone gates:

| ID | Topic | Dependency / Required By | Current Status |
| --- | --- | --- | --- |
| `OQ-01` | Workspace & organization/tenant isolation model | Before `M2` persistent schema & `M8` access control | Open (Proposed: single org + scoped workspaces) |
| `OQ-03` | Approved framework/stack, graph library, DB, CI & dependency licenses | Before `M2` implementation scaffolding | Open (Left intentionally open in `M0`) |
| `OQ-04` / `OQ-05` | Authentication (SSO/OIDC), RBAC/ABAC grants, sensitivity labels & reveal policy | Before `M2` auth design & `M8` pilot readiness | Open (Deny-by-default server projection required) |
| `OQ-06` / `OQ-10` | Hosting topology, network zone, storage (PostgreSQL + protected attachments), backup/DR | Before `M8` deployment readiness | Open (Hosting & storage target undecided) |
| `OQ-02` / `OQ-08` / `OQ-09` | Canonical hierarchy parent rules & draft/review/publish manifest policy | Before `M2` catalog & `M3` draft/publish | Open (Proposed: single parent, immutable releases) |
| `OQ-07` / `OQ-16` / `OQ-17` | Jira Assets field authority & Jira technical debt project/visibility mapping | Before `M6` real connector (fixtures proceed in `M6`) | Open (Proposed: read-only Jira-centric) |
| `OQ-13` | Monitoring platform API contract, check-mapping authority & staleness TTLs | Before `M7` real connector (fixtures proceed in `M7`) | Open (Optional; deferred past initial usable release) |
| `OQ-21` | Reconciling Antigravity `M0`–`M8` delivery sequence (`docs/MILESTONES.md`) with `docs/TECHNICAL_REQUIREMENTS.md` §16 baseline | Confirm during `M1` | Open (Proposed in `docs/MILESTONES.md`) |

## 6. Synthetic Data and Security Boundary

- Zero real bank names, sensitive infrastructure topologies, internal IP addresses, credentials, API keys, or production exports may enter GitHub or the remote workspace.
- All fixtures, examples, screenshots, and tests use **Bambuchabank**, the **Enterprise AI Agent** reference product, or generic fictional names.
- No production connectivity or external deployment is permitted from remote development sessions.
