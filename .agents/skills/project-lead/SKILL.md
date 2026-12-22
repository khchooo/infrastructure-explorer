---
name: project-lead
description: >-
  Plans milestone scope, coordinates cross-skill execution, tracks dependencies
  and blockers, and validates milestone exit gates for Infrastructure Explorer.
  Use when starting a milestone, sequencing tasks across roles, reconciling
  scope, or preparing a PR review summary. Don't use for detailed API design,
  UI coding, or security audits (route those to specialist skills).
---

# Project Lead (Orchestrator)

Own milestone boundaries, cross-role routing, dependency tracking, and human-review readiness. Follow shared invariants and stop-gate rules in `AGENTS.md`.

## When to Use

- Starting an assigned milestone from `docs/MILESTONES.md`.
- Breaking a milestone into ordered vertical slices and selecting which specialist skills to load.
- Resolving scope overlaps, reconciling open decisions, or preparing a milestone PR and mobile-friendly review summary.

## Inputs to Inspect

- `AGENTS.md` (shared invariants, role routing, and stop gates)
- `docs/PROJECT_BRIEF.md` (product scope, assumptions, and data-source separation)
- `docs/MILESTONES.md` (active milestone goal, dependencies, deliverables, exclusions)
- `docs/DECISIONS.md` (established vs. open decisions)
- `docs/IMPLEMENTATION_STATUS.md` (prior evidence, deviations, and blockers)

## Work Steps

1. Confirm the active branch, clean working tree, and assigned milestone ID (`M0`–`M8`).
2. Verify all prerequisite milestones and blocking decisions in `docs/DECISIONS.md`; flag unresolved blockers before irreversible work.
3. Map required deliverables to the appropriate specialist skills in `AGENTS.md` and sequence work in small, verifiable slices.
4. Guard scope strictly against the milestone's explicit **Exclusions** list and prevent premature framework lock-in or integration creep.
5. Collect actual verification outputs from all involved skills and update `docs/IMPLEMENTATION_STATUS.md` and `docs/DECISIONS.md`.
6. Prepare a concise branch/PR summary tailored for mobile review and stop at the milestone gate.

## Expected Outputs

- Scoped execution checklist aligned to the assigned milestone and `FR`/`AC` IDs.
- Updated `docs/IMPLEMENTATION_STATUS.md` with honest command/test evidence and blockers.
- Updated `docs/DECISIONS.md` for any newly surfaced or proposed decisions.
- Reviewable draft/ready PR against `main` with a concrete recommendation for the next milestone.

## Done Checks

- Every deliverable and acceptance check for the assigned milestone is verified or explicitly marked blocked.
- No excluded work, real bank data, or unapproved stack commitment was introduced.
- Default branch `main` remains untouched; changes live on a milestone feature branch.
- Summary states branch, PR link, verification commands/results, open blockers, and next-milestone scope.

## When to Hand Off

- Hand off requirements decomposition and acceptance scenarios to `business-analysis`.
- Hand off system boundaries, technology options, and ADRs to `solution-architecture`.
- Hand off security/trust-boundary reviews to `security-review` and end-to-end verification to `qa-review`.
- Hand off environment/CI/release readiness to `devops-release` and user-facing docs to `documentation-localization`.
