# Infrastructure Explorer — Codex repository instructions

## Mission and authoritative inputs

Build an internal architecture knowledge and presentation platform, not a monitoring system. Read `docs/TECHNICAL_REQUIREMENTS.md` before work. `reference/Infrastructure_Explorer_Concept_v4.html` is a visual reference only, not production source of truth. Explicit approved decisions in `docs/DECISIONS.md` supersede proposed defaults. Never convert open questions into established requirements. If files are supplied at repository root initially, place them into the documented locations or update paths explicitly.

## Non-negotiable product invariants

- Use synthetic data only in development and AI workflows. Never include actual bank names, sensitive topology, real internal addresses, credentials or production records. Use Bambuchabank or generic fictional examples.
- Default Architecture Mode; neon particles represent logical flows. No default Healthy status. Live status optional and deferred. No network scans, remediation, SSH, production requests or secret retrieval.
- One canonical object identity; diagram placements reference it. Reuse is not clone; clone is not layout copy. Removing a placement/edge does not delete canonical facts. Separate containment, relationships and presentation grouping.
- Selected-object Detailed View contains only its authorized direct children. External references belong in dependency/context views. Preserve drill-back state.
- Prevent hierarchy cycles, dangling references, unauthorized cross-scope reuse and stale writes through trusted backend validation and DB transactions. Published releases immutable; current authorization applies to all revisions.
- Server-side authorization, including search, render, history, export, docs and simulation. Sensitive toggle OFF by default; restricted values must not be sent in hidden payloads. Reveal requires explicit permission. Never store actual infrastructure secrets. Do not treat UI hiding as security.
- Simulation uses explicit dependency rules and assumptions, isolated from real systems and canonical state. No propagation inferred merely from arrow direction or containment. Unknown is not healthy.

## Working process

1. Read requirements, decisions, status, relevant code and tests. Identify specific FR/BR/AC IDs for this change.
2. Start with M0; implement one reviewed vertical slice at a time. Do not implement all milestones in one prompt. Blocking questions (workspace/tenant model, canonical hierarchy, access policy, stack) must be resolved before irreversible persistence or production security decisions. Reversible synthetic viewer work can proceed with documented proposed defaults.
3. Prefer a simple modular monolith. Proposed stack only: React/TypeScript, graph library, .NET API, PostgreSQL, approved SSO and protected file storage. Verify approved versions/licenses before installing. Do not add services, external CDNs, analytics, AI calls or integrations without requirement and approval.
4. Implement domain invariants, backend authorization, schema migration, API/UI, error handling and tests together. Keep object facts out of view layout. Use typed DTOs, schema validation, version tokens and idempotency as specified. Do not use mock security in production paths. Protect file uploads and safe renderers.
5. Preserve existing behavior unless explicitly changing it. No broad unrelated refactor or destructive migration without review. Keep sample reference HTML unchanged. No production deployment or live system access. Never overwrite user work or delete data automatically.
6. Test actual changes. Run formatter/linter/typecheck/build, targeted unit/integration/API/e2e tests and migrations as relevant. Add negative permission and concurrency tests for touched invariants. Report commands and actual results; never claim unexecuted tests passed. If tool/env unavailable, explicitly mark blocked/not run.
7. Update `docs/IMPLEMENTATION_STATUS.md` with requirement IDs, implementation location, test IDs/results, deviations, open decisions and next slice. Record architecture decisions in `docs/DECISIONS.md` with status Proposed/Approved and rationale. Keep README/runbook current. A placeholder or simulated UI is not a completed production capability.
8. Finish with a concise change summary, changed files, test evidence, risks, blockers and recommendation for next milestone. Stop at the agreed milestone gate for human review.

## Definition of done

A slice meets its documented acceptance criteria, preserves all applicable security/data invariants, includes automated tests and migrations, can be reproduced from local setup instructions, and clearly records unverified assumptions. The whole application is not production-ready until all required UAT/security/operations gates are approved. Optional monitoring and integrations are not MVP blockers.

## Governance extension and first cloud task
Read `docs/GOVERNANCE_ROADMAP.md` and `CODEX_FIRST_TASK.md`. Use baseline §16 milestone IDs until an approved decision revises them. Jira-centric technical debt is proposed, not approved. Do not implement a parallel authoritative debt lifecycle if that approach is selected. No real Jira integration, credentials or production access during M0. Planned architecture is not deployed architecture; do not overwrite current published facts from a target proposal.
