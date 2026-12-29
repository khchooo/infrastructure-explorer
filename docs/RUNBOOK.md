# Infrastructure Explorer — Operational & Deployment Runbook (`M8`)

This runbook documents repeatable deployment, corporate OIDC configuration, health checks, PostgreSQL backup/restore (`AC-037`), security headers, and rollback rules for an internal bank pilot.

> **Safety Gate:** Do **not** deploy to production or connect real corporate systems until human InfoSec, Architecture, and Operations sign-off is recorded in `docs/PILOT_UAT_CHECKLIST.md` and open decisions `OQ-04`, `OQ-05`, `OQ-06`, `OQ-10`, `OQ-14`, and `OQ-20` are closed in `docs/DECISIONS.md`.

---

## 1. Supported Runtime Architecture (`OQ-03`, `OQ-06`)

- **Frontend:** Static offline React 19 + TypeScript bundle (`frontend/Dockerfile`, `nginx:1.27-alpine`, zero external CDNs or telemetry).
- **Backend:** Modular monolith ASP.NET Core on `.NET 10 LTS` (`backend/Dockerfile`, non-root `app` user).
- **Database:** PostgreSQL `16.16` (single transactional store with schema-validated JSONB, containment-cycle trigger, release-immutability trigger, and audit-immutability trigger).
- **Reverse Proxy / TLS:** Bank-managed TLS termination reverse proxy sits in front of `web` (`127.0.0.1:8080`); `api` is never exposed directly to the public internet.

Reference containerized template: `docker-compose.prod.example.yml`.

---

## 2. Corporate OIDC Configuration (`OQ-04`)

Outside `ASPNETCORE_ENVIRONMENT=Development`, `DevAuthStartupGuard` enforces:
1. `Auth__EnableSyntheticDevAuth` **must be `false`** (startup refuses to boot if `true`).
2. `Auth__OidcAuthority` **must be set** and use `https://` when `Auth__OidcRequireHttpsMetadata=true`.
3. `Auth__OidcAudience` **must be set** and match the JWT `aud` claim issued by the corporate IdP (Keycloak / Microsoft Entra ID / ADFS).

### Required Environment Variables (Supply via Bank Secret Store)

```bash
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection="Host=<pg-host>;Port=5432;Database=infra_explorer;Username=<app-user>;Password=<from-secret-store>;SSL Mode=Require"

Auth__EnableSyntheticDevAuth=false
Auth__OidcAuthority="https://<corporate-idp-host>/realms/<realm>"
Auth__OidcAudience="infrastructure-explorer"
Auth__OidcRequireHttpsMetadata=true
Auth__OidcClockSkewSeconds=60

# Sensitive Reveal & Export Policy (confirm OQ-05)
Auth__RequireStepUpForReveal=true
Auth__RevealSessionTtlMinutes=15
Auth__AllowSensitiveExport=false

# Example Group-to-Workspace Role Mappings (confirm OQ-04)
Auth__OidcRoleMappings__0__GroupOrRole="bank-arch-core-editors"
Auth__OidcRoleMappings__0__WorkspaceKey="WS-BAMBUCHA-CORE"
Auth__OidcRoleMappings__0__Role="Editor"
Auth__OidcRoleMappings__0__Clearance="Restricted"
Auth__OidcRoleMappings__0__CanRevealSensitive=true

Auth__OidcRoleMappings__1__GroupOrRole="bank-sec-auditors"
Auth__OidcRoleMappings__1__WorkspaceKey="WS-BAMBUCHA-CORE"
Auth__OidcRoleMappings__1__Role="Viewer"
Auth__OidcRoleMappings__1__Clearance="Internal"
Auth__OidcRoleMappings__1__CanReadAudit=true
```

### Cryptographic Token Verification Rules (`OidcBearerTokenValidator`)
- Accepts only `RS256` and `ES256` JWS tokens; rejects `alg: none` and symmetric algorithms.
- Fetches JWKS from `{OidcAuthority}/.well-known/openid-configuration`, enforcing that `jwks_uri` stays on the same HTTPS host as `OidcAuthority` (SSRF defense).
- Validates signature, `iss`, `aud`, `exp`, `nbf`, and non-empty `sub`.
- Extracts `amr` MFA claims (`mfa`, `otp`, `hwk`, `swk`, `fido`, `webauthn`, `totp`) for step-up reveal enforcement.
- Deny-by-default: authenticated tokens with no matching `OidcRoleMappings` receive zero workspace grants.

---

## 3. Database Migrations & Zero-Seed Production Rule

- Apply EF Core migrations before starting new application instances:
  ```bash
  dotnet InfrastructureExplorer.Api.dll --migrate
  ```
- **Never** run `--seed` against a production or real-data pilot database (`--seed` is strictly for synthetic Bambuchabank development/test environments).
- Destructive schema changes are prohibited without a verified backup, migration test, and approved change plan (`NFR-05`).

---

## 4. Health, Readiness & Observability (`NFR-11`)

- `GET /health` — Liveness + database connectivity + `mode: "ArchitectureMode"` + `authMode` (no credentials or connection strings).
- `GET /health/ready` — Readiness probe verifying PostgreSQL connectivity **and** `pendingMigrations == 0` (returns HTTP `503` if migrations are pending or DB is unreachable).
- **Correlation IDs:** Every request receives or propagates a validated `X-Correlation-Id` response header, echoed in structured error responses and stored on new `audit_events` rows.
- **Security Headers:** API responses enforce `Cache-Control: no-store`, `Pragma: no-cache`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, and `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`.

---

## 5. Backup & Isolated Restore Verification (`AC-037`, `NFR-05`)

1. Take consistent custom-format PostgreSQL dumps:
   ```bash
   pg_dump -U <backup-role> -d infra_explorer -Fc -f /var/backups/infra_explorer_$(date -u +%Y%m%dT%H%M%SZ).dump
   ```
2. Verify restore regularly in an **isolated** non-production environment using `scripts/verify-backup-restore.sh`:
   ```bash
   PG_CONTAINER=infra-pg16 ./scripts/verify-backup-restore.sh
   ```
3. Confirm after restore:
   - Row counts match across `catalog_objects`, `catalog_relationships`, `builder_diagrams`, `builder_releases`, `api_contracts`, `object_reuse_grants`, `jira_asset_mappings`, `jira_tech_debt_items`, `monitoring_check_mappings`, and `audit_events`.
   - `trg_audit_events_immutable` blocks `UPDATE` and `DELETE` on `audit_events`.
   - `builder_release_immutable` blocks `UPDATE` and `DELETE` on `builder_releases`.
   - `/health/ready` returns HTTP `200`.

---

## 6. Optional Integrations Degradation (`AC-016`, `GOV-TD-008`)

- Both optional integrations (`M6` Jira Assets/Tech Debt and `M7` Live Status) remain strictly **disabled** in pilot unless their open decisions (`OQ-07`/`OQ-16`/`OQ-17` and `OQ-13`) are approved.
- Set `Integrations__Jira__Enabled=false` and `Integrations__LiveStatus__Enabled=false` to run core `M2`–`M5C` + `M8` Architecture Mode standalone with zero external calls.

---

## 7. Incident & Access Revocation Quick Actions

- **Revoke Cross-Workspace Object Access Immediately (`AC-026`):** Open `/admin-settings` as a home-workspace Admin and click **Revoke grant** (or `POST /api/v1/admin/reuse-grants/{grantId}/revoke`). Access is immediately removed from catalog, Enterprise Map, Dependency Explorer, and historical published releases, and logged in `audit_events`.
- **Inspect Security Denials & Exports (`AC-036`):** Open `/admin-audit` as `Auditor` or `Admin`, filter by `Outcome=Denied` or `Action=EXPORT_ARCHITECTURE_JSON`, and trace via `X-Correlation-Id`.
- **Revoke Compromised User:** Disable the account or remove groups in the corporate OIDC IdP; short-lived access tokens expire within token lifetime (`OQ-04`/`OQ-14`).
