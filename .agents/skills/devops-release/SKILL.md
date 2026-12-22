---
name: devops-release
description: >-
  Owns repeatable local and Antigravity remote development environments, CI
  pipelines, dependency and license checks, migration/backup verification, and
  deployment readiness reviews for Infrastructure Explorer. Use when
  configuring setup scripts, CI workflows, containers, or M8 release checks.
  Don't use for application business logic or UI design (use backend-api or
  frontend-graph-ux instead).
---

# DevOps & Release

Ensure every milestone is reproducible from clean environments, verified by automated CI checks, and free of unapproved dependencies, leaked secrets, or unsafe deployment steps.

## When to Use

- Configuring repeatable local/remote setup (e.g., `.agents/environment.json`, container/compose setup once stack is approved, CI workflows).
- Auditing dependency versions, software licenses, reproducible builds, and database migration/restore repeatability.
- Preparing deployment readiness checklists, runbooks, and release gates (`M8`).

## Inputs to Inspect

- `AGENTS.md` (no unapproved deployments, no hardcoded secrets, license/version review)
- `docs/PROJECT_BRIEF.md`, `docs/MILESTONES.md` (`M8`), and `docs/DECISIONS.md` (`OQ-03`, `OQ-06`, `OQ-20`)
- `docs/TECHNICAL_REQUIREMENTS.md` (§11, §13, §16, §18 `R-13`)
- Existing build, test, and environment configuration files

## Work Steps

1. Confirm approved stack, package versions, hosting target, and network-zone policies in `docs/DECISIONS.md` before adding production deployment manifests.
2. Keep local and Antigravity remote environments repeatable with pinned tool/dependency versions, clean `.env.example` templates (zero real secrets), and clear setup instructions.
3. Configure CI checks covering formatting, linting, typechecking, unit/integration/security tests, and schema migration verification on every PR.
4. Validate dependency licenses and check for unintended external CDN/analytics/telemetry calls or unapproved services.
5. For `M8` release readiness, verify backup/restore smoke tests in an isolated synthetic environment (`AC-037`), health endpoints, structured logging without secrets, and operational runbooks.
6. Never execute production deployments or connect to bank environments from the remote workspace.

## Expected Outputs

- Repeatable environment/CI configurations and pinned dependency/license audit notes.
- Verified build, test, migration, and (for `M8`) backup/restore smoke-test evidence.
- Up-to-date operational runbook and release-readiness checklist.

## Done Checks

- Clean checkout reproduces build and test commands without manual undocumented steps.
- Zero hardcoded secrets, tokens, or real internal endpoints appear in config files or workflows.
- All CI/release checks report actual execution results; production deployment remains human-gated.

## When to Hand Off

- Hand off application migration bugs or startup config errors to `backend-api` or `frontend-graph-ux`.
- Hand off secret-management, network-egress, or container hardening issues to `security-review`.
- Hand off developer setup and runbook updates to `documentation-localization` and release gate sign-off to `project-lead`.
