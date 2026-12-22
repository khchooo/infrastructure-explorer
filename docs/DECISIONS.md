# Decision log — Infrastructure Explorer

Initial state: 2026-12-11. See `docs/TECHNICAL_REQUIREMENTS.md` §17 for the complete decision register and owners. Only explicitly confirmed items are established.

| ID | Status | Decision |
|---|---|---|
| DEC-01 | Established | Architecture knowledge/presentation is the main purpose; live status optional. |
| DEC-02 | Established | New object builder, reuse, hierarchy and selected-object-only separate detail view. |
| DEC-03 | Established direction | Video/V4-style neon logical-flow visualization; screenshot-informed navigation. |
| OQ-01 | Open | Workspace and organization/tenant security boundaries. |
| OQ-08 | Open | Confirm one canonical containment parent and reusable references, versus multiple ownership parents. |
| OQ-03 | Open | Confirm stack, approved dependencies and deployment. |
| OQ-04/05 | Open | Confirm authorization, sensitivity and reveal policy. |
| OQ-02/09 | Open | Confirm review, publication and snapshot policy. |

All remaining proposed decisions are open as specified in §17. No implementation assumptions are approved simply by appearing in this file.

## 2026-12-12 extension
The product owner expressed an enterprise-wide platform ambition; exact expanded scope remains proposed. See `docs/GOVERNANCE_ROADMAP.md`.

| ID | Status | Decision |
|---|---|---|
| OQ-16 | Open | Jira-centric technical debt authority vs hybrid/local; workflow/risk mapping. |
| OQ-17 | Open | Debt integration release gate, permissions, synchronization and progress. |
| OQ-18 | Open | AS-IS/TO-BE model and promotion authority. |
| OQ-19 | Open | Business process/service source and impact rules. |
| OQ-20 | Open | Cloud data boundary and dependency approval. |

## 2026-12-22 M0 Antigravity workspace setup
Reconciled Antigravity remote workspace setup on branch `setup/antigravity-skills` without locking application frameworks or altering `reference/Infrastructure_Explorer_Concept_v4.html`.

| ID | Status | Decision | Rationale |
|---|---|---|---|
| DEC-AGY-01 | Proposed | Route named orchestrator/specialist roles in `AGENTS.md` to `.agents/skills/<name>/SKILL.md` instead of `.agents/agents/*.md` for Remote Agents sessions. | Official Antigravity docs confirm `.agents/agents/*.md` loads on App/CLI/IDE/Remote Control hosts, while cloud Remote Agents auto-load `AGENTS.md` and `.agents/skills/*`. |
| DEC-AGY-02 | Proposed | Separate three data sources explicitly: (1) Explorer architecture catalog/relationships, (2) optional Jira Assets/debt fixtures, (3) central read-only Live Status adapter (`Unknown` when stale/unavailable, `Unmonitored` when unmapped). | Prevents monitoring or CMDB gaps from blocking or corrupting Architecture Mode. |
| OQ-21 | Open | Confirm `docs/MILESTONES.md` (`M0`–`M8`) as the active delivery sequence superseding `docs/TECHNICAL_REQUIREMENTS.md` §16 ordering, and decide where §8 failure simulation slots. | Aligns milestone order with the revised Antigravity delivery plan while retaining `FR`/`BR`/`AC` traceability. Confirm in `M1`. |
| OQ-22 | Open | Confirm removal of redundant root archive `Infrastructure_Explorer_Codex_Package.zip` once extracted `docs/*` and `reference/Infrastructure_Explorer_Concept_v4.html` are reviewed and merged. | Preserved in `M0` to avoid deleting user-uploaded files automatically. |
