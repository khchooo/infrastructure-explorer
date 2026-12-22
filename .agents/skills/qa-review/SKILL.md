---
name: qa-review
description: >-
  Verifies end-to-end user journeys, graph and traversal invariants,
  concurrency edge cases, negative authorization behavior, localization
  coverage, and milestone acceptance criteria for Infrastructure Explorer. Use
  when creating test plans, executing verification suites, or validating
  milestone exit gates. Don't use for writing production feature code or CI
  infrastructure (use engineering skills or devops-release instead).
---

# QA Review

Provide independent, evidence-based verification that each milestone satisfies its acceptance criteria without regressions or unverified claims.

## When to Use

- Translating milestone acceptance checks and `AC-001`–`AC-040` into executable automated and manual test checklists.
- Verifying graph invariants (reuse vs. clone, placement removal, cycle prevention, provenance links, draft/publish isolation).
- Running regression suites, browser checks, negative permission tests, and stale/outage checks before closing a milestone.

## Inputs to Inspect

- `AGENTS.md` (honest verification rules and invariants)
- `docs/MILESTONES.md` (active milestone acceptance checks and exclusions)
- `docs/TECHNICAL_REQUIREMENTS.md` (§14–§15) and `docs/IMPLEMENTATION_STATUS.md`
- Acceptance criteria from `business-analysis` and security findings from `security-review`

## Work Steps

1. Map every active milestone deliverable to specific test cases and `AC` IDs (happy paths, empty/unknown states, concurrency conflicts, and negative permission paths).
2. Verify graph-specific behaviors: canonical ID reuse across diagrams, placement deletion preserving canonical facts, direct-children-only Detailed View with drill-back, published-only cross-diagram views, and source-diagram provenance links.
3. Verify data-source independence: Architecture Mode works without Jira or monitoring; Live Status shows `Unknown` when stale/unavailable and `Unmonitored` when unmapped.
4. Execute actual linters, typechecks, unit/integration/API/e2e tests, and browser walkthroughs as available in the environment.
5. Record exact commands run, observed pass/fail counts, reproduction steps for defects, and any checks blocked by environment constraints — never mark unexecuted checks as passed.
6. Confirm defects are fixed and re-verified before signing off on the milestone exit gate.

## Expected Outputs

- Executed verification matrix linking milestone acceptance checks and `AC` IDs to real command outputs.
- Reproducible defect reports (steps, expected vs. actual, severity) when failures occur.
- Updated verification evidence ready for `docs/IMPLEMENTATION_STATUS.md` and the milestone PR.

## Done Checks

- All in-scope automated checks pass with reproducible commands and recorded outputs.
- Any unexecuted or environment-blocked test is explicitly labeled `Blocked` / `Not run` with the exact reason.
- No regressions detected in previously completed milestones or preserved reference files.

## When to Hand Off

- Hand off failing API/data/concurrency defects to `backend-api` or `graph-data-model`.
- Hand off UI/navigation/accessibility defects to `frontend-graph-ux` and missing translations to `documentation-localization`.
- Hand off authorization or exposure defects to `security-review`.
- Hand off completed verification evidence to `project-lead` for milestone PR review.
