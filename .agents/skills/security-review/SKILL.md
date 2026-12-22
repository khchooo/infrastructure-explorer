---
name: security-review
description: >-
  Reviews authentication, server-side authorization, sensitive-data projection,
  secrets handling, trust boundaries, audit logging, and infrastructure data
  exposure risks for Infrastructure Explorer. Use when reviewing API routes,
  data schemas, integrations, exports, or pilot readiness. Don't use for visual
  layout styling or general functional QA (use frontend-graph-ux or qa-review
  instead).
---

# Security Review

Enforce defense-in-depth for sensitive bank architecture knowledge: deny by default, server-side authorization everywhere, zero secrets in storage/git, and verifiable auditability.

## When to Use

- Reviewing any schema, API, search, export, documentation upload, simulation, or integration change for data-exposure or privilege-escalation risks.
- Auditing sensitive-data toggle behavior, historical revision authorization, and cross-scope object reuse.
- Evaluating deployment readiness, SSO/RBAC/ABAC controls, and audit logging before pilot acceptance (`M8`).

## Inputs to Inspect

- `AGENTS.md` (security, synthetic-data, and sensitive-toggle invariants)
- `docs/PROJECT_BRIEF.md`, `docs/DECISIONS.md` (`OQ-01`, `OQ-04`, `OQ-05`, `OQ-10`, `OQ-14`, `OQ-20`)
- `docs/TECHNICAL_REQUIREMENTS.md` (§12, §15 `AC-021`–`AC-029`, `AC-036`, `AC-039`, §18 risks `R-02`, `R-06`, `R-10`)
- Changed API handlers, queries, DTOs, frontend state, and fixtures

## Work Steps

1. Verify synthetic-data compliance: scan diffs and fixtures for real bank names, internal IPs, hostnames, credentials, tokens, or production exports.
2. Audit server-side authorization on every code path (render, search, where-used, traversal, history, export, docs, simulation, integrations, live-status) — confirm unauthorized objects/edges/counts are never leaked via shared references or cached aggregates.
3. Verify sensitive-data controls: toggle defaults OFF, restricted fields are omitted from default network payloads (never merely hidden in CSS/UI), explicit permission is required for reveal, and revealed state is never cached persistently or leaked in default exports.
4. Check input/content safety: XSS/SVG/Markdown sanitization, safe file upload handling (type/size/quarantine), SSRF prevention on integration/monitoring connectors, and SQL/query parameterization.
5. Verify audit logging records actor, action, target revision, timestamp, and outcome for mutations, publishes, reveals, and exports without logging secret values (`AC-036`).
6. Classify findings by severity (`Critical`, `High`, `Medium`, `Low`), specify exact remediation steps, and require negative security test evidence before sign-off.

## Expected Outputs

- Concise security review summary with severity-ranked findings and concrete fixes.
- Verification matrix covering applicable security acceptance cases (`AC-021`–`AC-029`, `AC-036`, `AC-039`).
- List of unresolved security blockers requiring human/InfoSec sign-off before pilot or production.

## Done Checks

- Zero `Critical` or unresolved `High` security vulnerabilities remain in the reviewed slice.
- Direct API and negative-permission test coverage is verified (not UI-only checks).
- No real secrets, credentials, or production topology exist in git, logs, or artifacts.

## When to Hand Off

- Hand off API authorization, projection, and audit fixes to `backend-api`.
- Hand off client state clearing and safe rendering fixes to `frontend-graph-ux`.
- Hand off connector auth/egress hardening to `integrations`, `live-status`, and `devops-release`.
- Hand off automated negative-security regression tests to `qa-review`.
