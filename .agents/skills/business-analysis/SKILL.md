---
name: business-analysis
description: >-
  Writes user stories, end-to-end workflows, edge cases, and testable
  acceptance criteria with FR/BR/AC traceability for Infrastructure Explorer.
  Use when refining milestone scope, reviewing the prototype baseline, or
  defining observable behavior for catalog, builder, map, explorer, or detail
  views. Don't use for technical schema design or code implementation (use
  solution-architecture, graph-data-model, or engineering skills instead).
---

# Business Analysis

Translate stakeholder goals into unambiguous user stories, operational workflows, and testable `Given/When/Then` acceptance criteria grounded in `docs/PROJECT_BRIEF.md` and `docs/TECHNICAL_REQUIREMENTS.md`.

## When to Use

- Establishing the product baseline from `reference/Infrastructure_Explorer_Concept_v4.html` and `docs/TECHNICAL_REQUIREMENTS.md`.
- Writing or refining user stories, edge cases, and acceptance scenarios for a milestone.
- Clarifying actor journeys across IT Operations, architects, application owners, security reviewers, and management.

## Inputs to Inspect

- `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md`
- `docs/TECHNICAL_REQUIREMENTS.md` (§1–§6, §14–§15) and `docs/GOVERNANCE_ROADMAP.md`
- `docs/DECISIONS.md` (distinguish established requirements from open questions)
- `reference/Infrastructure_Explorer_Concept_v4.html` (functional and visual reference)

## Work Steps

1. Identify target personas, goals, and relevant `FR`/`BR`/`AC` IDs for the milestone.
2. Document step-by-step user workflows (happy paths, empty/unknown states, stale/revoked-access states, and error recovery).
3. Separate confirmed requirements from assumptions and open questions; never silently promote a proposal to an established requirement.
4. Define synthetic business examples (e.g., Bambuchabank systems or the Enterprise AI Agent reference product) with zero real bank details.
5. Write testable `Given/When/Then` acceptance criteria covering functional behavior, visibility boundaries, and provenance expectations.
6. Record any unresolved product questions in `docs/DECISIONS.md` with clear owners and required-by milestones.

## Expected Outputs

- Concise user stories and workflow definitions tied to milestone deliverables.
- Traceable `Given/When/Then` acceptance criteria referencing `FR`/`BR`/`AC` IDs.
- Explicit list of assumptions, out-of-scope items, and open product decisions.

## Done Checks

- Every acceptance criterion is observable, unambiguous, and testable without live bank systems.
- Product invariants from `AGENTS.md` (Architecture Mode default, canonical reuse, scoped detail view, data-source separation) are preserved.
- Open questions are explicitly logged rather than guessed.

## When to Hand Off

- Hand off system boundaries and component responsibilities to `solution-architecture`.
- Hand off entity, relationship, and provenance semantics to `graph-data-model`.
- Hand off interaction layouts and accessibility flows to `frontend-graph-ux`.
- Hand off test plan execution and regression checks to `qa-review` and localization terminology to `documentation-localization`.
