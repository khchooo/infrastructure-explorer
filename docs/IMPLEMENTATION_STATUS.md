# Implementation status

Status: `M0` merged on `main` (`802e01e`); `M1` design baseline complete on branch `milestone/m1-baseline` (pending human review and decision approval). No application source code, frameworks, or production integrations have been implemented yet. `reference/Infrastructure_Explorer_Concept_v4.html` remains untouched as a standalone visual reference.

| Milestone | Status | Scope / Evidence | Blockers |
|---|---|---|---|
| `M0` | **Completed** (`main` @ `802e01e`, PR #1) | Root `AGENTS.md`, 12 skills under `.agents/skills/`, `docs/PROJECT_BRIEF.md`, `docs/MILESTONES.md`, extracted baseline docs & V4 reference | None |
| `M1` | **Ready for review** (`milestone/m1-baseline`) | `docs/ARCHITECTURE_BASELINE.md` (V4 audit, `OQ-21` simulation placement, `E2E-M1-01` acceptance scenario, core graph/versioning/provenance model, three-source separation, M2 boundary), updated `docs/DECISIONS.md`, `docs/MILESTONES.md`, `docs/IMPLEMENTATION_STATUS.md` | Human review of M1 draft PR |
| `M2` | Not started (Next) | Object catalog, typed relationships, auth/classification foundation (synthetic dev auth), synthetic seed dataset | Human approval of `OQ-01`, `OQ-08`, `OQ-03a` (backend/frontend stack), `OQ-03b` (PostgreSQL), `OQ-04` (auth contract), `OQ-05` (classification/DTO projection); recommended confirmation of `OQ-21` |
| `M3`–`M5` | Not started | Architecture Builder (`M3`), Enterprise Map & Dependency Explorer provenance (`M4`), Object Details/API Catalog/`EN`-`HY`-`RU`/Enterprise AI Agent (`M5`) | Complete `M2`; confirm `OQ-03c`, `OQ-02`/`OQ-09` before `M3` and `OQ-11` before `M5` |
| `M6`–`M7` | Not started (Optional) | Read-only Jira Assets & technical debt links (`M6`), Live Status central read-only monitoring adapter (`M7`) | Optional post-core integrations; resolve `OQ-07`, `OQ-13`, `OQ-16`, `OQ-17` before real connectors |
| `M8` | Not started | Corporate SSO/OIDC, full RBAC/ABAC & sensitivity reveal policy, audit, deployment readiness, pilot acceptance | Resolve `OQ-04` (corporate IdP), `OQ-05` (step-up), `OQ-06`, `OQ-10`, `OQ-14`, `OQ-20` before pilot |
| `M9` | Proposed post-pilot (`OQ-21`) | Isolated Failure Simulation (§8) and saved presentation scenarios | Confirm `OQ-21` and `OQ-12` |

## Activity Log

- **2026-12-12:** Governance roadmap and Codex M0 prompt added. No application code or tests executed.
- **2026-12-22 (`M0` — Merged via PR #1 into `main` at `802e01e`):**
  - Replaced accidental 1-byte `docs` file with `docs/`, extracted verbatim starter baseline docs & V4 HTML from `Infrastructure_Explorer_Codex_Package.zip`, extended `AGENTS.md`, created 12 skills under `.agents/skills/`, authored `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md`, verified Antigravity Remote Agents custom-agent loading, and validated frontmatter/paths/budgets/synthetic-data compliance.
- **2026-12-22 (`M1` on `milestone/m1-baseline`):**
  - Audited `reference/Infrastructure_Explorer_Concept_v4.html`: confirmed 0 external CDN URLs, 4 fictional maps, 7 flow palettes, and `parentSnapshot` drill-back restore; identified contradictions/gaps (defaults all nodes to `Healthy`, 100% English-only with 0 Armenian/Cyrillic strings, map-local duplicated IDs, 1-level drill-down only, no provenance/builder/API catalog/AI Agent product).
  - Reconciled `docs/TECHNICAL_REQUIREMENTS.md` §16 with `docs/MILESTONES.md` (`OQ-21`), proposing §8 Failure Simulation in post-pilot `M9` and embedding workspace/classification/policy hooks into `M2`–`M5`.
  - Authored `docs/ARCHITECTURE_BASELINE.md` with synthetic acceptance scenario `E2E-M1-01` traced to `FR`/`BR`/`AC` IDs, core graph/versioning/provenance model, move/reuse/remove semantics, three-source separation, proposed architecture decisions, and `M2` implementation boundary.
  - Updated `docs/DECISIONS.md`, `docs/MILESTONES.md`, and `docs/IMPLEMENTATION_STATUS.md`. Preserved `Infrastructure_Explorer_Codex_Package.zip` and `reference/Infrastructure_Explorer_Concept_v4.html` unchanged. No application code scaffolded.

- **2026-12-28 (developer tooling review branch `setup/codex-skill-pack`):** Added opt-in text-only Ponytail and Unslop project adaptations with upstream attribution, preserved existing 12 roles, and documented five pending external tool installations and review gates in `docs/CODEX_SKILL_PACK.md`. Reviewed instruction text and compatibility with repository constraints; local SkillSpector scans and Codex discovery verification remain pending. No application code, milestone status, or gate changes.
