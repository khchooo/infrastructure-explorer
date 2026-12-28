# Infrastructure Explorer — Repository Instructions

## Product Purpose

Build **Infrastructure Explorer**, an internal bank infrastructure catalog, architecture knowledge platform, and interactive architecture map for IT Operations, architects, application owners, security reviewers, and management. It is an architecture knowledge and presentation platform, **not** a monitoring, discovery, or remediation system.

Core capabilities are defined in `docs/PROJECT_BRIEF.md` and `docs/TECHNICAL_REQUIREMENTS.md`, including reusable catalog objects with stable IDs, a visual Architecture Builder with typed directional relationships, an Enterprise Map and Dependency Explorer with relationship provenance, an object detail view (internal services, dependencies, and provided/consumed APIs), draft/published diagram versions, EN/HY/RU localization, an Enterprise AI Agent synthetic reference product, and optional read-only Jira Assets, technical debt links, and Live Status integrations.

## Authoritative Inputs and Precedence

Read these documents before changing code or plans:
1. `docs/DECISIONS.md` — **Approved** decisions supersede proposed defaults. Never convert open questions into established requirements.
2. `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md` — Product scope, workspace setup, data-source boundaries, open decisions, and Antigravity milestone plan (`M0`–`M8`).
3. `docs/TECHNICAL_REQUIREMENTS.md` and `docs/GOVERNANCE_ROADMAP.md` — Detailed functional/non-functional baseline (`FR`/`BR`/`AC` IDs) and proposed governance extensions.
4. `docs/IMPLEMENTATION_STATUS.md` — Current milestone state, verified evidence, and blockers.
5. `reference/Infrastructure_Explorer_Concept_v4.html` — Standalone visual/functional reference only; preserve unchanged and never treat as production code or verified topology.

Keep `CODEX_FIRST_TASK.md` and `Infrastructure_Explorer_Codex_Package.zip` untouched unless explicitly asked to remove them.

## Non-Negotiable Product Invariants

- **Synthetic data only:** Never include real bank names, sensitive topology, real internal IP addresses/hostnames, credentials, or production exports in GitHub, fixtures, prompts, or the remote workspace. Use Bambuchabank, the synthetic Enterprise AI Agent product, or generic fictional examples.
- **Architecture Mode by default:** Animated flows represent logical relationships, not measured traffic. No default `Healthy` status. No network scans, SSH, device control, remediation, secret retrieval, or production requests.
- **Separate data sources:** Keep (1) Explorer architecture catalog and relationships, (2) external inventory and technical debt links (e.g., Jira Assets / Jira), and (3) monitoring Live Status strictly separated.
  - Cross-diagram views (`Enterprise Map`, `Dependency Explorer`) read **published** architecture data and preserve the source diagram provenance of each relationship.
  - Optional Live Status runs through a central read-only adapter consuming configured monitoring API results with explicit timestamps: report `Unknown` when stale or unavailable and `Unmonitored` when no check is mapped.
- **Canonical identity vs. placements:** One canonical object identity; diagram placements reference it. Reuse is not clone; clone is not layout copy. Removing a placement or edge does not delete canonical facts. Keep containment, typed relationships, and presentation grouping distinct.
- **Scoped object detail:** Selected-object Detailed View displays only its authorized direct children/internal services; external dependencies and provided/consumed APIs remain distinct. Preserve drill-back state.
- **Transactional integrity and immutability:** Prevent hierarchy cycles, dangling references, unauthorized cross-scope reuse, and stale writes via backend validation, optimistic concurrency tokens, idempotency keys, and database transactions. Published releases are immutable; current authorization applies to all revisions.
- **Server-side authorization and sensitivity:** Enforce authorization server-side across render, search, history, export, docs, and simulation. Sensitive-data toggle is OFF by default; restricted values must never be sent in hidden payloads. Reveal requires explicit permission. Never store real infrastructure secrets. UI hiding is not security.
- **Isolated simulation:** Dependency/failure simulation uses explicit rules and assumptions, isolated from real systems and canonical state. Never infer propagation solely from arrow direction or containment. `Unknown` is not healthy.
- **Planned vs. current state:** Planned/TO-BE proposals must never silently overwrite current published architecture facts.

## Roles and Skill Routing

### Antigravity Native Custom Agent Verification

Verified against official Antigravity documentation (`antigravity.google/docs/subagents`, `antigravity.google/docs/remote-agents`, `antigravity.google/docs/learn/how-agents-work`, `antigravity.google/docs/customization-discovery`) and this remote session:
- Antigravity's repository custom-agent format is `.agents/agents/<name>.md` (or `.agents/agents/<name>/agent.md`), supported on **Antigravity App, Antigravity CLI, IDE extensions, and paired Remote Control hosts**.
- **Cloud Remote Agents** automatically load `AGENTS.md` / `GEMINI.md` rules and `.agents/skills/<name>/SKILL.md` skills, and do **not** auto-load repository `.agents/agents/*.md` custom agent definitions.
- Therefore, in Remote Agent sessions the main agent operates as the **Orchestrator** and applies the specialist roles directly via `.agents/skills/<skill-name>/SKILL.md` (and may optionally invoke transient runtime subagents for parallel read/review tasks without relying on `.agents/agents/*.md`).

### Named Roles and Routing Table

Load the matching skill under `.agents/skills/<skill-name>/SKILL.md` before performing work in that domain:

| Role | Skill | Primary Ownership |
| --- | --- | --- |
| **Orchestrator / Project Lead** | `project-lead` | Milestone scoping, cross-skill routing, dependency tracking, acceptance gates, PR handoff |
| **Business Analyst** | `business-analysis` | User stories, workflows, edge cases, testable acceptance criteria (`FR`/`AC` traceability) |
| **Solution Architect** | `solution-architecture` | System boundaries, technology options, data-source separation, ADR/decision logging |
| **Graph Data Modeler** | `graph-data-model` | Stable object IDs, typed relationships, draft/published versions, traversal, provenance |
| **Backend API Engineer** | `backend-api` | API contracts, storage schema, validation, transactions, migrations, server-side projection |
| **Frontend Graph UX Engineer** | `frontend-graph-ux` | Architecture Builder, Enterprise Map, Dependency Explorer, object details, keyboard UX, responsive layouts |
| **Integrations Engineer** | `integrations` | Read-only Jira Assets inventory mapping, API metadata, technical debt links, fixture adapters |
| **Live Status Engineer** | `live-status` | Central read-only monitoring adapter, check mapping, status normalization, timestamps, `Unknown`/`Unmonitored` |
| **Security Reviewer** | `security-review` | Authorization, trust boundaries, secrets handling, sensitivity redaction, auditability, data exposure |
| **QA Reviewer** | `qa-review` | User journeys, graph/concurrency regressions, negative auth tests, acceptance verification |
| **DevOps / Release Engineer** | `devops-release` | Repeatable local/remote environments, CI checks, migrations/backup checks, release readiness |
| **Documentation & Localization Specialist** | `documentation-localization` | User/developer docs, translation keys, EN/HY/RU terminology consistency |

### Optional development tooling skills

The project-local `ponytail` and `unslop` text adaptations are opt-in helpers, not replacement roles. Load only when explicitly requested. They cannot override the required project roles, approved decisions (including DEC-03), acceptance checks or milestone gates. External plugins, lifecycle hooks, CLI tools, MCP connections, model providers and credentials require separate review. See `docs/CODEX_SKILL_PACK.md`.

## Milestone Workflow

1. **Inspect first:** Check branch, git status, `docs/MILESTONES.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md`, and relevant `FR`/`BR`/`AC` IDs.
2. **One milestone per branch/PR:** Work on a dedicated feature branch (never push directly to `main`). Do not combine multiple milestones or jump ahead into unapproved work.
3. **Keep framework choices open until approved:** Do not lock in backend/frontend frameworks, database vendors, SSO providers, or hosting without an explicit approved decision in `docs/DECISIONS.md`.
4. **Build vertical slices cleanly:** When implementation begins (post-M0), deliver domain invariants, backend authorization, schema migrations, API/UI, error handling, and automated tests together. Prefer a simple modular monolith without unapproved external services, CDNs, analytics, or AI calls.
5. **Document every milestone:** Update `docs/IMPLEMENTATION_STATUS.md` with actual commands/results and `docs/DECISIONS.md` with Proposed/Approved status and rationale. Keep `README.md` current.
6. **Stop at the milestone gate:** Open a draft/review PR against `main` summarizing scope, changed files, checks run, decisions, and blockers. **Stop after the assigned milestone** so the human reviewer can review and approve on mobile or desktop before starting the next milestone in a fresh conversation.

## Safety Boundaries and Validation Rules

- **Data safety:** Synthetic fixtures only; zero real bank names, internal IPs, secrets, tokens, or production records in git, logs, or PRs.
- **No unauthorized external access:** Never contact bank systems, run network scans, execute production deployments, or bypass network/sandbox/permission controls.
- **Preserve existing work:** Never overwrite user work, modify `reference/Infrastructure_Explorer_Concept_v4.html`, or delete data automatically without explicit approval.
- **Honest verification:** Run relevant linters, typechecks, builds, validators, unit/integration/API/e2e/security tests for touched areas. Report exact commands and observed outcomes. Never mark unexecuted or blocked checks as passed.
- **No placeholder completion:** Stubs or simulated UI controls are not completed production capabilities; label assumptions and deferred items explicitly.
- **Mobile-friendly review output:** End every milestone with a concise summary listing branch, PR link, key deliverables, checks run, blockers, and a concrete recommendation for the next milestone.
