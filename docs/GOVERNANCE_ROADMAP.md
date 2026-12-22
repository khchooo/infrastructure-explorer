# Infrastructure Explorer — Governance extension (v1.1)
Date: 2026-12-12 | Status: proposed, pending product/security/architecture approval

## Scope and precedence
The product owner expressed the ambition to evolve Infrastructure Explorer into an enterprise-wide infrastructure platform. The core established purpose remains architecture, knowledge and presentation, with optional live status. The technical requirements v1.0 remain the detailed baseline; this extension records subsequent proposals, not new approved commitments. Where this extension suggests a change (especially technical debt ownership and delivery sequence), record an approved decision before implementing it. Do not introduce duplicate Jira or CMDB workflows.

## Product roadmap
| Release | Proposed scope | Gate |
|---|---|---|
| Foundation | Canonical object catalog, reusable references, hierarchy, relationships, viewer and builder, documentation, search, sensitive-data policy, versioning and presentation | M0–M5, followed by simulation/presentation and hardening (M6–M7) per baseline |
| Infrastructure governance | Technical debt overlays, Jira integration, architecture reviews, lifecycle and backup/DR knowledge | Approved Jira ownership, permissions and integration design |
| Architecture intelligence | Cross-system impact, business-service/process mapping, dependency explanations, scenario validation | Approved dependency semantics and data quality |
| Strategic IT management | AS-IS/TO-BE comparisons, migration roadmaps, EOL/EOS, costs and architectural compliance | Approved planning/version model and source authority |
| Advanced integrations | Optional Jira Assets sync, live health, discovery and read-only AI/MCP access | Separate security review; no prerequisite for core functionality |

The original milestone IDs in Technical Requirements §16 are authoritative until explicitly revised. In particular, M2 is persistence/identity/policy, not the later informal alternative milestone list. Begin M0 only. Technical debt integration has been proposed as MVP in the subsequent discussion; exact release gate remains open. Provide synthetic debt examples in viewer work if approved, without integrating a real Jira instance.

## Proposed source-of-truth allocation
- Explorer: canonical architecture model, relationships, diagrams, documentation, historical releases and scenario definitions.
- Jira: technical debt records and remediation tasks (recommended Jira-centric option C; not yet approved). Formal risk acceptance belongs to the authorized risk governance process. No duplicated editable debt workflows in Explorer if C is selected.
- Jira Assets: existing inventory facts, governed mapping to Explorer object IDs. No silent overwrite of authoritative fields.
- Monitoring: external live telemetry, optional; no monitoring prerequisite or implied actual traffic from animations.
- EGP: enterprise process governance; no duplicate general workflow engine.

## Technical debt proposed requirements
A debt item describes a known weakness; a risk describes possible consequences; a remediation issue describes work. They are separate, many-to-many links. Proposed project TDM and issue type Technical Debt are configurable, not existing Bank configuration. Jira issue IDs (plus source instance ID) provide stable identity; keys/URLs can change. Explorer may own mapping between its object IDs and Jira references, subject to approval.

| ID | Proposed behavior | Acceptance evidence |
|---|---|---|
| GOV-TD-001 | Map authorized Jira issues through configurable project/type/JQL; default read-only integration; use synthetic fixtures first. | Changing key does not duplicate debt; unmapped issues flagged. |
| GOV-TD-002 | Link one debt to multiple canonical objects and multiple Jira remediation issues; show authorized Where Used and reciprocal navigation. | Shared object in two diagrams shows same debt once per object; totals deduplicate by debt ID. |
| GOV-TD-003 | Optional diagram overlay shows severity/counts independent of health mode; drill into permitted records. | Toggle off hides debt overlay, not architecture; no restricted counts or labels leak. |
| GOV-TD-004 | Present categorized register, severity, business impact, owner, status, target/review date, remediation and validation evidence. | Missing/unknown values clearly labelled; filters respect access. |
| GOV-TD-005 | Map lifecycle: Identified → Assessment → Prioritized → Planned → In progress → Validation → Resolved; deferred/accepted risk is not resolved; return to remediation when validation fails. | All linked tasks done does not automatically resolve debt. Closure follows Jira validation and required evidence. |
| GOV-TD-006 | Progress may display completed eligible remediation issues / all eligible issues; zero issues = not applicable; weights require approval. | Two of five eligible issues complete = 40%; cancelled/excluded and inaccessible issue semantics explicit; no inference of hidden items. |
| GOV-TD-007 | Report active debt, severity, aging, overdue, deferrals, opened vs resolved, remediation cost and recurring cost where known. | Date/status mappings documented; unknown cost not zero; historical metrics reproducible and permission-scoped. |
| GOV-TD-008 | Retrieve via approved REST API, scheduled reconciliation; webhook events optional later. Record last successful sync, partial failure and stale state; idempotent upsert. | Source outage does not silently mark debt resolved; duplicates and out-of-order events safe. |
| GOV-TD-009 | Enforce Jira issue-level visibility and Explorer object authorization on server; current permissions apply to search, history, exports, overlays and aggregates. | Revoked user cannot access cached restricted metadata; fail closed if source authorization cannot be established. |
| GOV-TD-010 | Optional future authorized create/link in Jira; explicit user intent, idempotency, audit and timeout reconciliation. | Retry does not create duplicate issue; no writes in MVP without approval. |
| GOV-TD-011 | Support debt principal (remediation estimate), interest (incremental recurring cost), cost of delay and risk exposure separately. | Units, period, assumptions and source visible; no fabricated monetary valuation of risk. |

## Proposed future strategic capabilities
- AS-IS vs TO-BE: model planned architecture separately from current approved releases; compare objects, relationship changes, risks and intended migration stages. Reuse canonical identities where appropriate, but do not silently change existing facts from a proposal. Compare pinned revisions; planned additions marked as planned. Link proposed change to Jira work and debt. Publication of target design is not evidence of deployment. Validate actual change before updating current state.
- Business impact: map business processes → business applications → services → technical and physical infrastructure via explicit typed relationships. Identify affected entities under scenario assumptions; distinguish direct and indirect, confirmed and potential impact. Unknown or restricted data makes results incomplete. No inference of actual outage from a modeled failure.
- Technology lifecycle: track vendor support evidence and last verified dates, planned upgrades, owners and review dates. Do not automatically claim EOL from an unverified source.
- Architecture compliance: versioned internal standards, review evidence and exceptions with owner/expiry; distinguish pass/fail/unknown. Do not claim regulatory compliance automatically.
- Cost: distinguish estimates from actual financial records, CAPEX/OPEX, currency and effective date. No replacement for financial system.
- AI/MCP: optional read-only authorized retrieval, provenance and current access checks; no external disclosure or production actions without separately approved policy.

## Additional open decisions
| ID | Decision | Owner (proposed) | Required by |
|---|---|---|---|
| OQ-16 | Jira-centric debt vs hybrid vs independent, project/workflow/field mappings, risk acceptance ownership | Product/Jira/risk owners | Before debt persistence or integration |
| OQ-17 | Debt integration MVP vs subsequent release; visibility mechanism, sync cadence and progress rules | Product/IAM/Jira owners | Before integration |
| OQ-18 | Planned architecture version model, promotion authority, relationship to change management | Architecture owner | Before target-state implementation |
| OQ-19 | Business process and service authority, impact rules and completeness policy | Business/architecture owners | Before impact implementation |
| OQ-20 | Cloud development and private repository approved data boundary, dependency allowlist | Security/DevOps | Before cloud use |

All examples must be fictional. No real Bank names, IPs, credentials, inventories, risk records or topology in cloud development. A private repository is not in itself a security authorization. No actual system access, production deployment or external sharing.
