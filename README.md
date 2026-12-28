# Infrastructure Explorer

Internal bank infrastructure catalog, architecture knowledge platform, and interactive architecture map. Currently in **`M0` (Antigravity development workspace setup)** — no application source code or production deployment exists yet.

## Antigravity Remote Workspace (`M0`)

- `AGENTS.md` — Mandatory repository instructions, product invariants, named orchestrator/specialist role routing, milestone stop gates, and safety/validation rules.
- `.agents/skills/<skill-name>/SKILL.md` — 12 reusable repository skills (`project-lead`, `business-analysis`, `solution-architecture`, `graph-data-model`, `backend-api`, `frontend-graph-ux`, `integrations`, `live-status`, `security-review`, `qa-review`, `devops-release`, `documentation-localization`).
- `docs/CODEX_SKILL_PACK.md` — Optional Codex tooling: two opt-in project skills and a security-first rollout guide for external plugins and CLIs.
- `docs/PROJECT_BRIEF.md` — Product scope, repository audit, data-source separation, Antigravity custom-agent verification, and open decisions.
- `docs/MILESTONES.md` — Reconciled `M0`–`M8` delivery plan separating the initial usable release from optional Jira Assets/debt (`M6`) and Live Status (`M7`) integrations.

## Baseline Specification and Reference Files

- `docs/TECHNICAL_REQUIREMENTS.md` — Detailed v1.0 baseline, processes, acceptance cases (`AC-001`–`AC-040`), and delivery gates.
- `docs/GOVERNANCE_ROADMAP.md` — Proposed v1.1 extension: Jira-centric technical debt, business impact, AS-IS/TO-BE, and strategic governance.
- `docs/DECISIONS.md` — Established directions, proposed decisions, and open questions (`OQ-01`–`OQ-22`).
- `docs/IMPLEMENTATION_STATUS.md` — Current milestone tracker, verification evidence, and blockers.
- `reference/Infrastructure_Explorer_Concept_v4.html` — Standalone visual reference prototype (open locally in a browser; preserved unchanged).
- `CODEX_FIRST_TASK.md` — Original Codex Cloud M0 prompt (preserved for reference).
- `Infrastructure_Explorer_Codex_Package.zip` — Original uploaded starter archive (preserved until removal is approved via `OQ-22`).

## Rules and Safety

- Use **synthetic data only** (Bambuchabank, synthetic Enterprise AI Agent reference product, or generic fictional examples). Never commit real bank names, internal addresses, credentials, or production records.
- Work one milestone per branch/PR and keep `main` unchanged until reviewed.
- Architecture Mode is the default; live monitoring and Jira integrations are optional and decoupled.
- No production access or external deployment from remote sessions.
