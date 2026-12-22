---
name: backend-api
description: >-
  Designs and implements backend API contracts, persistence schemas, database
  migrations, domain validation, concurrency controls, and server-side
  authorization projection for Infrastructure Explorer. Use when building
  endpoints, repositories, transactions, or schema migrations. Don't use for
  frontend graph UI, monitoring normalization rules, or CI pipelines (use
  frontend-graph-ux, live-status, or devops-release instead).
---

# Backend API

Build trustworthy, transactionally consistent APIs and persistence layers that enforce all domain and authorization invariants on the server.

## When to Use

- Defining typed API contracts (DTOs, request/response schemas, error envelopes, pagination/filtering).
- Implementing catalog CRUD, Architecture Builder draft/publish endpoints, Enterprise Map / Dependency Explorer query endpoints, or object detail + API catalog endpoints.
- Writing database migrations, relational constraints, optimistic concurrency tokens, and idempotency handling.

## Inputs to Inspect

- `AGENTS.md` and `docs/DECISIONS.md` (confirm approved stack/database before irreversible persistence code)
- `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md`
- `docs/TECHNICAL_REQUIREMENTS.md` (§4, §9, §11, §12, §15)
- Data model specifications from `graph-data-model`

## Work Steps

1. Confirm stack and persistence decisions in `docs/DECISIONS.md` before adding database or framework dependencies.
2. Design typed DTOs and explicit schema validation for all inputs; reject invalid object types, hierarchy cycles, dangling endpoints, and stale version tokens with deterministic error codes.
3. Wrap multi-record mutations (hierarchy move, draft publish, bulk import, retirement) in database transactions with optimistic concurrency checks and idempotency keys where specified.
4. Enforce server-side authorization and sensitivity projection on every read, search, traversal, history, and export route; never serialize restricted fields when sensitive mode is OFF or unpermitted.
5. Keep object canonical facts separate from diagram layout/placement tables and ensure cross-diagram query endpoints read published snapshots with source-diagram provenance.
6. Write reversible migrations and co-located unit, database integration, concurrency, and negative authorization tests.

## Expected Outputs

- Versioned API contracts and server implementation matching the milestone scope.
- Database schema migrations and synthetic seed loaders.
- Automated unit, integration, concurrency, and negative permission tests with recorded execution output.

## Done Checks

- Stale writes return explicit conflict responses without clobbering newer revisions (`AC-012`).
- Publish retries with the same idempotency key do not duplicate releases or audit records (`AC-013`).
- Direct API calls cannot bypass view-level or object-level authorization or expose hidden sensitive fields (`AC-021`–`AC-026`, `AC-039`).
- Migrations apply cleanly on a fresh database and all targeted backend checks pass.

## When to Hand Off

- Hand off API payloads and error states to `frontend-graph-ux`.
- Hand off external fixture connectors to `integrations` and read-only status adapters to `live-status`.
- Hand off auth/projection/injection checks to `security-review` and API/contract regression suites to `qa-review`.
- Hand off container/migration automation to `devops-release`.
