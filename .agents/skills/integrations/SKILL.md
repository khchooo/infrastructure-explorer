---
name: integrations
description: >-
  Designs and implements read-only external inventory mappings for Jira Assets,
  API metadata ingestion, and Jira technical debt issue links using synthetic
  fixtures for development in Infrastructure Explorer. Use when mapping
  external asset IDs, syncing fixture inventories, or linking technical debt
  records. Don't use for real-time monitoring status adapters or core graph
  persistence (use live-status or backend-api instead).
---

# Integrations

Connect optional external inventory, API metadata, and Jira technical debt records cleanly without coupling core architecture browsing to external systems or overwriting authoritative facts.

## When to Use

- Implementing read-only Jira Assets inventory import and mapping external asset IDs to canonical Explorer object IDs.
- Modeling or importing external API catalog metadata (provided/consumed APIs) alongside object facts.
- Implementing read-only Jira technical debt issue links, sync state, and synthetic fixtures for development and testing.

## Inputs to Inspect

- `AGENTS.md` (synthetic-only rule, separate data sources, no real Jira access/credentials in remote development)
- `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md` (`M5`, `M6`)
- `docs/GOVERNANCE_ROADMAP.md` (`GOV-TD-001`–`GOV-TD-011`) and `docs/DECISIONS.md` (`OQ-07`, `OQ-16`, `OQ-17`)
- Canonical object identity rules from `graph-data-model`

## Work Steps

1. Confirm source-of-truth boundaries in `docs/DECISIONS.md` before persisting external sync mappings; default to read-only integration.
2. Build fixture-backed connectors first using 100% synthetic Jira Assets records, API metadata, and technical debt issues (stable external instance + issue/asset IDs so key renames do not create duplicates).
3. Keep external inventory records and technical debt links in dedicated mapping/adapter boundaries so imports never silently overwrite authoritative Explorer architecture relationships or diagrams.
4. Implement dry-run validation, idempotent upsert, conflict/unmapped reporting, and sync metadata (`last_successful_sync`, partial failure, stale indicator).
5. Enforce fail-closed authorization for linked Jira/inventory metadata so revoked or unauthorized users never see cached restricted issue summaries or counts.
6. Ensure the application runs with full core functionality when all external integrations are disabled or unreachable.

## Expected Outputs

- Fixture-backed adapter contracts, mapping schemas, and synthetic test payloads.
- Idempotent import/sync and conflict-reporting logic with sync health metadata.
- Automated tests covering key renames, duplicate deliveries, source outages, unmapped records, and unauthorized metadata redaction.

## Done Checks

- Zero real Jira URLs, tokens, bank asset exports, or live production calls exist in the repository.
- Source outages preserve last known state marked stale rather than marking technical debt resolved or deleting objects (`GOV-TD-008`).
- No duplicated editable technical debt workflow is introduced if Jira-centric ownership is selected (`OQ-16`).

## When to Hand Off

- Hand off canonical ID mapping constraints to `graph-data-model` and persistence/migration work to `backend-api`.
- Hand off credential isolation, permission enforcement, and SSRF/injection review to `security-review`.
- Hand off integration UI panels/badges to `frontend-graph-ux` and failure-mode verification to `qa-review`.
