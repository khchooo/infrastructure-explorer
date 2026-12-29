# Infrastructure Explorer — Pilot UAT & Go/No-Go Acceptance Checklist (`M8`)

Use this checklist for formal human review by **Product Owner**, **Enterprise Architecture**, **Information Security (AppSec/IAM)**, and **IT Operations** before authorizing an internal bank pilot.

---

## 1. Automated & Verified Engineering Gates (Completed on Synthetic Data)

- [x] **M2–M5C Core Architecture Platform:** Canonical object catalog, Architecture Builder (draft isolation, optimistic concurrency, four-eyes immutable releases), Enterprise Map, Dependency Explorer with published provenance, Scoped Object Detail (`AC-005`), API Catalog, `EN`/`HY`/`RU` UI, ASH Light/Dark design system, and 7-domain synthetic portfolio.
- [x] **M6 Optional Read-Only Jira Assets & Technical Debt (Fixture-First):** Key-rename idempotency, conflict preservation without mutating Explorer, outage stale state, optional diagram overlay, fail-closed auth, and clean disabled degradation.
- [x] **M7 Optional Read-Only Live Status Monitoring Adapter (Fixture-First):** Architecture Mode default (`AC-016`), deterministic TTL normalizer (`Unknown` when stale/outage, `Unmonitored` when unmapped, zero default `"Healthy"`), opt-in diagram overlay, and `/live-status` registry.
- [x] **M8 Security, Audit & Deployment Readiness:**
  - [x] `35/35` backend unit, PostgreSQL 16 integration, OIDC RS256 JWT, immutability, XSS/SVG, reveal-session, sanitized-export, and grant-revocation tests passing (`-warnaserror`).
  - [x] `10` frontend test suites / `16` tests passing; `0` Biome format/lint errors; `0` high/critical `npm audit` vulnerabilities.
  - [x] `5/5` real Chromium Playwright M8 E2E scenarios passing (`0` console errors, `0 px` mobile overflow at `390×844`).
  - [x] `AC-037` isolated PostgreSQL backup/restore smoke test executed and verified (`scripts/verify-backup-restore.sh`: `12/12` tables + both immutability triggers intact).
  - [x] Zero real bank names, IPs, credentials, or production exports in repository or fixtures.

---

## 2. Human Stakeholder Pre-Pilot Sign-Off Gates (Required Before Real Data)

### Information Security & IAM
- [ ] **`OQ-04` Corporate OIDC Registration:** Provision internal OIDC client (Keycloak / Entra ID / ADFS), confirm `OidcAuthority`, `OidcAudience`, group-to-role claims (`OidcRoleMappings`), and token revocation/logout behavior.
- [ ] **`OQ-05` Classification & Step-Up Policy:** Confirm final bank classification labels, confirm `Auth__RequireStepUpForReveal=true` and `RevealSessionTtlMinutes`, and confirm `AllowSensitiveExport=false` policy.
- [ ] **`OQ-14` Audit Retention & Offboarding:** Confirm PostgreSQL `audit_events` archival/retention period and offboarding revocation SLA.
- [ ] **Independent AppSec Penetration / Static Review:** Review `docs/SECURITY_REVIEW_M8.md`, HTTP headers, CSP, and OIDC deployment configuration.

### IT Operations & Infrastructure
- [ ] **`OQ-06` Internal Hosting & RPO/RTO:** Approve container hosting environment (Linux VM Compose or internal OpenShift/Kubernetes), TLS termination proxy, PostgreSQL sizing, backup schedule, and RPO/RTO targets.
- [ ] **`OQ-10` Protected Attachment Storage (if docs upload enabled):** Provision internal S3-compatible bucket + malware scanning service before exposing document upload endpoints.
- [ ] **`OQ-20` Dependency & Image Allowlist:** Approve `.NET 10` / `npm` package list and base container images (`dotnet/aspnet:10.0`, `nginx:1.27-alpine`, `postgres:16.16`) inside internal registry.
- [ ] **Dry-Run Internal Restore Drill:** Execute `scripts/verify-backup-restore.sh` against the bank's staging PostgreSQL instance using synthetic data.

### Product Owner, Accessibility & Optional Integrations
- [ ] **`NFR-07` Assistive Technology Check:** Complete formal screen-reader pass (NVDA / JAWS / VoiceOver) on pilot views.
- [ ] **`OQ-11` Terminology Sign-Off:** Confirm final `EN` / `ՀՅ` / `РУ` glossary in `docs/LOCALIZATION_GLOSSARY.md`.
- [ ] **Optional Integrations Decision:** Confirm whether pilot launches with `Integrations__Jira__Enabled=false` and `Integrations__LiveStatus__Enabled=false`, or approve `OQ-07`/`OQ-16`/`OQ-17` (Jira) and `OQ-13` (Monitoring) before building live connectors.

---

## 3. Pilot Go / No-Go Sign-Off Record

| Role | Reviewer Name | Decision (`Go` / `No-Go` / `Conditional`) | Date | Notes |
| --- | --- | --- | --- | --- |
| Product Owner | _Pending_ | _Pending_ | — | — |
| Enterprise Architect | _Pending_ | _Pending_ | — | — |
| InfoSec / AppSec | _Pending_ | _Pending_ | — | — |
| IT Operations | _Pending_ | _Pending_ | — | — |
