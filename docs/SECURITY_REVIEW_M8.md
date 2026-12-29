# M8 Security Review, Traceability & Dependency Audit

**Reviewed Branch:** `feature/m8-access-audit-pilot-readiness`  
**Review Date:** 2026-12-29  
**Data Classification of Repo & Fixtures:** 100% Synthetic (`Bambuchabank`), zero real bank identifiers, IPs, credentials, or production exports.

---

## 1. Security Findings Summary

| Severity | Open Count | Notes |
| --- | --- | --- |
| **Critical** | **0** | No critical vulnerabilities identified in implemented scope. |
| **High** | **0** | All high-priority controls enforced server-side and verified with automated negative tests. |
| **Medium (Pilot-Gated)** | **6 Open Decisions** | External corporate IdP wiring (`OQ-04`), final step-up MFA & classification labels (`OQ-05`), production hosting/RPO-RTO (`OQ-06`), protected S3 attachment store & AV scanner (`OQ-10`), audit retention/offboarding (`OQ-14`), and package allowlist sign-off (`OQ-20`) require human InfoSec/IT sign-off before production onboarding. |
| **Low (Manual Pending)** | **1** | Formal assistive-technology screen-reader verification remains pending (`NFR-07`). |

---

## 2. Security Acceptance Criteria Traceability (`AC-021`–`AC-029`, `AC-036`, `AC-037`, `AC-039`)

| ID | Control / Requirement | Enforcement Mechanism | Verification Evidence |
| --- | --- | --- | --- |
| `AC-021` | Sensitive fields omitted by default across render/search/export/network payloads | Server-side DTO projection (`CatalogProjectionMapper`), `Cache-Control: no-store`, zero sensitive fields in `builder_releases`, Enterprise Map, Global Search, and default sanitized JSON export | `M2CatalogIntegrationTests`, `M4EnterpriseMapTests`, `M5ObjectDetailApiIntegrationTests`, `M8SecurityAuditPilotTests` |
| `AC-022` | Unauthorized viewer denied reveal toggle & direct reveal API | `AuthorizationPolicyService.CanRequestRevealGlobally` + `POST /api/v1/sensitive-access/reveal` returns `403 SENSITIVE_REVEAL_DENIED` and audits denial | `M2CatalogIntegrationTests`, `M8SecurityAuditPilotTests` |
| `AC-023` | Reveal expiry / hide clears session & returns safe projection | Bounded TTL in `sensitive_reveal_sessions`, `POST /api/v1/sensitive-access/hide` revokes immediately and logs `SENSITIVE_REVEAL_REVOKED`, UI resets state on identity switch | `M8SecurityAuditPilotTests`, `AdminSecurityViews.test.tsx`, `M8-E2E-02` |
| `AC-024` | Hidden shared objects never leak names, edges, metadata, or counts | Server-side post-authorization filtering across Catalog, Enterprise Map, Dependency Explorer, Portfolio Overview, Jira Debt, Live Status, and Sanitized Export | `M2`–`M8` backend integration tests (`35/35` passing) |
| `AC-025` | Cross-workspace reuse grant allows view/placement but never canonical edits | `AuthorizationPolicyService.CanEditObject` requires home-workspace `Editor` + clearance | `M2CatalogIntegrationTests`, `M3` builder tests |
| `AC-026` | Revoked clearance/grant immediately blocks live and historical releases | `POST /api/v1/admin/reuse-grants/{id}/revoke` + re-authorization on every historical release read | `M2CatalogIntegrationTests`, `M8SecurityAuditPilotTests` |
| `AC-027` | Sensitive reveal ON does **not** authorize sensitive export | `POST /api/v1/exports/architecture` denies `includeSensitive=true` (`403 SENSITIVE_EXPORT_DENIED`) unless both `Auth:AllowSensitiveExport=true` AND explicit `CanExportSensitive` grant exist; default export omits all sensitive fields | `M8SecurityAuditPilotTests`, `M8-E2E-02` |
| `AC-028` | Restricted documents / quarantined attachments | Attachment storage & AV scan remain deferred pending `OQ-10` (no unverified upload endpoint exposed in M8) | Explicit deferral documented in `docs/DECISIONS.md` and `docs/PILOT_UAT_CHECKLIST.md` |
| `AC-029` | Malicious HTML/SVG/URL rejected server-side | `SecurityInputSanitizer` rejects `<script>`, `<svg>`, `on*=`, `javascript:`, `vbscript:`, `data:text/html`, `file:`, `gopher:` with `422 UNSAFE_INPUT_REJECTED`; strict CSP & `X-Content-Type-Options: nosniff` headers | `M8SecurityAuditPilotTests` (`<script>`, `<svg onload=...>`, `javascript:alert(1)`) |
| `AC-036` | Immutable audit log with actor, action, target, correlation ID, outcome, zero secrets | PostgreSQL trigger `trg_audit_events_immutable` blocks `UPDATE`/`DELETE` (`SQLSTATE 23514`); `/api/v1/admin/audit` restricted to `Auditor`/`Admin` | `M8SecurityAuditPilotTests`, `M8-E2E-03`, `M8-E2E-04`, `verify-backup-restore.sh` |
| `AC-037` | Isolated backup & restore preserves records, manifests, and audit integrity | `scripts/verify-backup-restore.sh` executed `pg_dump -Fc` -> `pg_restore` into isolated DB verifying 12 tables + both immutability triggers | Executed live on PostgreSQL 16.16 (`89,633` bytes dump, 12/12 tables & 2/2 triggers verified) |
| `AC-039` | Direct unauthenticated / cross-scope API calls & tampered tokens rejected | `DevAuthStartupGuard` + `OidcBearerTokenValidator` (RS256/ES256, rejects expired, wrong `aud`/`iss`, tampered sig, `alg:none`, and `X-Dev-User` when disabled) + non-disclosing `404` + correlation IDs | `M8SecurityAuditPilotTests` (`M8_OidcJwtAuth...`) |

---

## 3. Dependency & License Inventory (`OQ-20`)

No unapproved third-party packages, CDNs, analytics SDKs, or AI runtime dependencies were introduced in M8.

### Backend (`.NET 10.0` Direct NuGet Packages)
| Package | Version | Project | License |
| --- | --- | --- | --- |
| `Microsoft.AspNetCore.OpenApi` | `10.0.15` | `Api` | MIT |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.0` | `Api` (build-time only) | MIT |
| `System.Security.Cryptography.Pkcs` | `11.0.1` | `Api` | MIT |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.0` | `Infrastructure` | PostgreSQL License |

### Frontend (`npm` Direct Packages — `npm audit --audit-level=high`: **0 vulnerabilities**)
| Package | Version | Scope | License |
| --- | --- | --- | --- |
| `react` / `react-dom` | `19.3.1` | Runtime | MIT |
| `@xyflow/react` | `12.12.1` | Runtime | MIT |
| `elkjs` | `0.12.2` | Runtime (lazy-loaded) | EPL-2.0 (dual EPL-2.0 OR GPL-3.0-or-later) |
| `vite` / `@vitejs/plugin-react` | `8.4.6` / `6.4.0` | Build | MIT |
| `typescript` | `7.1.2` | Build | Apache-2.0 |
| `@biomejs/biome` | `2.6.12` | Dev/Lint | MIT OR Apache-2.0 |
| `vitest` / `jsdom` / `@testing-library/*` | `4.1.12` / `31.3.0` / `16.3.3` | Test | MIT |

---

## 4. Residual Risks Requiring Human InfoSec Sign-Off Before Pilot
1. Register corporate OIDC client & verify live token revocation/logout semantics with IAM team (`OQ-04`, `OQ-14`).
2. Confirm bank classification label wording and whether `Auth__RequireStepUpForReveal` is mandatory for all workspaces (`OQ-05`).
3. Confirm internal container hosting zone, TLS certificates, PostgreSQL HA/backup retention, and RPO/RTO (`OQ-06`).
4. Approve internal S3-compatible attachment storage & antivirus scanning service before enabling document uploads (`OQ-10`).
