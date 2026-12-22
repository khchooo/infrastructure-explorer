---
name: solution-architecture
description: >-
  Defines system boundaries, module responsibilities, data-source separation,
  technology evaluations, and architecture decision records (ADRs) for
  Infrastructure Explorer. Use when comparing framework/storage/hosting
  options, designing cross-cutting boundaries, or updating docs/DECISIONS.md.
  Don't use for fine-grained graph traversal rules or UI styling (use
  graph-data-model or frontend-graph-ux instead).
---

# Solution Architecture

Maintain a clean, simple modular-monolith architecture with explicit trust boundaries, strict separation of data sources, and transparent decision records.

## When to Use

- Defining or reviewing module boundaries across catalog, builder, enterprise map, dependency explorer, integrations, and monitoring adapters.
- Evaluating stack, graph library, database, authentication/SSO, file storage, or hosting options before commitment.
- Recording proposed or approved architecture decisions in `docs/DECISIONS.md`.

## Inputs to Inspect

- `AGENTS.md` and `docs/PROJECT_BRIEF.md`
- `docs/DECISIONS.md` and `docs/MILESTONES.md`
- `docs/TECHNICAL_REQUIREMENTS.md` (§11–§13, §17–§18) and `docs/GOVERNANCE_ROADMAP.md`
- Existing code/manifests (if present in later milestones)

## Work Steps

1. Map the milestone's architectural boundaries and verify separation across the three data sources:
   - Explorer canonical architecture catalog & published diagrams
   - External inventory & technical debt links (Jira Assets / Jira)
   - Central read-only Live Status monitoring adapter
2. Keep framework, database, SSO, and hosting choices explicitly **Proposed** until approved in `docs/DECISIONS.md`; compare options with license, operational, and security trade-offs.
3. Prefer a simple modular monolith with clear internal module interfaces and no unapproved external services, CDNs, or telemetry.
4. Define failure-isolation behavior so optional integrations (Jira Assets, Live Status) can be disabled or unavailable without degrading core architecture browsing.
5. Document architecture decisions (context, options, proposed/approved choice, consequences, and reversibility) in `docs/DECISIONS.md`.

## Expected Outputs

- Clear module/boundary diagrams or specifications (text/Mermaid) aligned to the milestone.
- Decision entries in `docs/DECISIONS.md` marked `Proposed` or `Approved` with owners and decision gates.
- Explicit non-functional constraints (reproducibility, concurrency, auditability, graceful degradation).

## Done Checks

- No irreversible stack, schema, or hosting commitment is made without an approved decision.
- Architecture Mode operates with zero dependency on live monitoring or Jira connectivity.
- Server-side authorization and sensitive-data boundaries are explicitly enforced at API/service seams, not UI-only.

## When to Hand Off

- Hand off canonical identity, versioning, traversal, and provenance rules to `graph-data-model`.
- Hand off REST/DTO contracts, storage schema, and migrations to `backend-api`.
- Hand off external adapter contracts to `integrations` and `live-status`.
- Hand off threat modeling and trust-boundary sign-off to `security-review` and runtime/CI topology to `devops-release`.
