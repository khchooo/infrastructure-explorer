---
name: live-status
description: >-
  Owns the optional central read-only monitoring adapter, object-to-check
  mapping, status normalization, timestamps, and Unknown/Unmonitored
  stale-data semantics for Infrastructure Explorer. Use when designing or
  building Live Status overlays, fixture monitoring connectors, or freshness
  rules. Don't use for Architecture Mode logical flows, failure simulation, or
  Jira inventory sync (use frontend-graph-ux, graph-data-model, or
  integrations instead).
---

# Live Status

Model Live Status strictly as an optional, central, read-only adapter that consumes configured monitoring API results without turning Infrastructure Explorer into a monitoring platform.

## When to Use

- Designing or implementing the central read-only monitoring adapter and fixture monitoring connector (`M7`).
- Defining object-to-check mapping, normalized status taxonomy, freshness thresholds, and stale/unavailable behavior.
- Ensuring Architecture Mode remains completely independent of Live Status availability.

## Inputs to Inspect

- `AGENTS.md` (Architecture Mode default, no default Healthy status, `Unknown`/`Unmonitored` rules, no direct probing)
- `docs/PROJECT_BRIEF.md` and `docs/MILESTONES.md` (`M7`)
- `docs/TECHNICAL_REQUIREMENTS.md` (§1, §7.2, `OQ-13`, `AC-016`)
- Canonical object IDs from `graph-data-model`

## Work Steps

1. Confirm Live Status is opt-in and disabled by default; Architecture Mode must load and work cleanly with zero monitoring configuration (`AC-016`).
2. Design a central read-only adapter consuming configured monitoring API responses (starting with a synthetic fixture connector) — never run network scans, direct host probes, SSH, or remediation actions.
3. Separate object-to-check mapping tables from canonical architecture facts so adding, changing, or removing monitoring checks never alters diagrams or published versions.
4. Normalize incoming monitoring states into explicit, honest states including:
   - Configured operational states from the monitoring API (with source name and `observed_at` / `fetched_at` timestamps)
   - `Unknown` when monitoring API results are stale, timed out, errored, or unavailable
   - `Unmonitored` when no monitoring check is mapped to the object
5. Define explicit staleness TTLs and server-side authorization checks so Live Status never leaks status for unauthorized objects or masks stale data as healthy.
6. Write automated tests covering fresh statuses, expired/stale timestamps transitioning to `Unknown`, unmapped objects showing `Unmonitored`, adapter outage fallback, and permission scoping.

## Expected Outputs

- Read-only monitoring adapter interface, synthetic fixture connector, and object-to-check mapping contract.
- Status normalization and staleness evaluation logic with explicit timestamps.
- Automated unit and integration tests for fresh, stale (`Unknown`), unmapped (`Unmonitored`), and outage cases.

## Done Checks

- No default `Healthy` state is ever inferred from missing, stale, or unmapped monitoring data.
- Disabling or breaking the monitoring adapter does not degrade Architecture Mode, Enterprise Map, or Dependency Explorer.
- No direct network scanning, live credentials, or monitoring vendor lock-in exist in the codebase.

## When to Hand Off

- Hand off API endpoints and storage of check mappings to `backend-api`.
- Hand off opt-in Live Status visual overlays, timestamps, and `Unknown`/`Unmonitored` indicators to `frontend-graph-ux`.
- Hand off outbound endpoint allowlisting, credential handling, and authorization checks to `security-review`.
- Hand off staleness and outage regression checks to `qa-review`.
