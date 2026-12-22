# Infrastructure Explorer
## Enterprise IT Architecture & Knowledge Platform — Technical Requirements for Codex

| Document control | Value |
|---|---|
| Version | 1.0 — proposed implementation baseline |
| Date | 2026-12-11 |
| Organization | Bambuchabank (placeholder) |
| Audience | Product owner, architecture, IT operations, security, developers, QA, Codex |
| Status | Draft for review; not a production authorization |
| Primary visual reference | Infrastructure_Explorer_Concept_v4.html |

## 0. How to use this specification

**Package update (2026-12-12):** See `GOVERNANCE_ROADMAP.md` for subsequent proposed enterprise governance, Jira-centric technical debt, target architecture and impact-analysis extensions. These do not supersede established decisions or the original milestone numbering without approval. In particular, the earlier simple local debt-note model is provisional pending OQ-16.

This is a consolidated technical requirements specification, not a declaration that all design decisions are approved. **Established (E)** identifies requirements explicitly requested or clarified by the product owner. **Proposed (P)** identifies recommended behavior, including detailed defaults and implementation choices, requiring review. **Future (F)** identifies deferred functionality. **TBD** identifies unresolved decisions. Unless marked E or F, normative `shall` statements define the proposed MVP contract. Codex may implement reversible foundation work against this draft, but must not silently treat material open decisions as approved or deploy to production. The accompanying AGENTS.md defines coding rules. No real bank names, confidential infrastructure, passwords, tokens or production data may be supplied to AI development workflows.

### 0.1 Evidence and established requirements

- E-01: The application is an internal interactive infrastructure presentation and knowledge platform, not primarily a monitoring platform. Real-time health retrieval is not mandatory.
- E-02: Visual reference: the user's 41-second infrastructure video and the V4 HTML prototype. Use dark blue backgrounds, dotted canvas, category-colored cards, glowing curved connections, animated logical traffic and interactive navigation.
- E-03: Clicking Detailed View on a selected object opens a separate view of that object's internal services only, not the complete parent system. Keep external dependencies available separately.
- E-04: Users need a builder to create new objects, reuse existing objects and maintain an object hierarchy.
- E-05: The initial concept contains four illustrative infrastructure systems: Jira Data Center, Digital Banking, Payment Processing and Data Center & DR. These are fictional examples, not verified production inventories.
- E-06: The latest screenshot visibly shows documentation search (Ctrl+K), a sensitive-data toggle with data currently hidden, overall infrastructure, network/VLAN, dual channels and failures, access/firewall, VPN, Proxmox/VM, PostgreSQL, S3 storage, 1C server, backups and a partially visible cloud/migration section. The cloud/DR grouping is a proposed adaptation; lower navigation is partially obscured; no undocumented capability is inferred from the screenshot. The navigation and sensitive toggle are inputs to the proposed requirements, not evidence of their security implementation.
- E-07: Management presentations must be possible with an interactive prototype; production design shall preserve this interaction model.

Source priority: explicit user clarifications > this reviewed specification > reference HTML/video. The V4 HTML uses hardcoded sample data and isolated simplified failure models; preserve its visual behavior, not its hardcoded architecture or default simulated Healthy labels. This specification intentionally extends the prototype to a normalized persistent model.

## 1. Objectives, boundaries and success criteria

| Goal | Outcome | Evidence of success |
|---|---|---|
| BG-01 | Central architecture knowledge | Authorized user finds an object, documentation and current owner from one search |
| BG-02 | Reusable architecture model | Shared identity has one canonical ID and appears in multiple views |
| BG-03 | Explain complex infrastructure | Presenter navigates from enterprise map to a node's own service diagram and back |
| BG-04 | Self-service diagram design | Editor creates, connects, arranges and publishes a new diagram without code changes |
| BG-05 | Explain resilience | User simulates modeled failures and sees explainable downstream impact without contacting real infrastructure |
| BG-06 | Protect internal knowledge | Unauthorized user cannot obtain restricted fields or assets via UI, direct API, search or export |
| BG-07 | Maintain trustworthy documentation | Changes, versions, review dates, sources and accountable owners are visible |

In scope: catalog, type designer, hierarchy, object editor, relationship catalog, graphical builder, multiple views per model, viewer and presenter, configurable navigation, documentation, search, sensitivity controls, lifecycle, audit, import/export, offline-style demo seed, simulation, administration and authentication.

Out of scope for initial MVP: active network discovery/scanning; device control; automated remediation; incident management and alerting; log analytics; performance monitoring; replacement of existing CMDB/monitoring; actual traffic inspection; storage of real infrastructure credentials; external public sharing; cloud-hosted AI processing; production-system writes. Future read-only status/CMDB integrations shall never be prerequisites to architecture browsing. Do not develop multi-tenant SaaS or a general workflow engine unless approved.

## 2. Actors, identity and operating model (P)

| Role | Responsibilities |
|---|---|
| Viewer | Read authorized published views, navigate hierarchy, search and read knowledge |
| Presenter | Viewer capabilities; compose/present authorized views and run safe simulations |
| Editor | Create drafts, objects, relationships, documents and layouts within granted scope |
| Object owner | Accountable for technical accuracy, lifecycle and review of assigned records; ownership does not itself grant access |
| Publisher/Reviewer | Validate and publish scoped releases; review changes and affected views |
| Catalog administrator | Configure types, attributes, relation types, navigation and visual presets |
| Security administrator | Manage permission grants, field sensitivity, security policies and access review |
| Platform administrator | Operate application and technical settings; no implicit right to confidential content |
| Auditor | Read authorized history and audit evidence, not edit business data |

Proposed MVP is one internal organization with multiple logical workspaces (e.g. enterprise/shared, applications, networks, data centers, security). Cross-workspace reuse is authorized explicitly. Workspaces are not separate tenants or physically isolated databases; if legal-entity segregation is required, resolve OQ-01 before schema commitment. Use internal SSO; map immutable identity-provider subject IDs and approved groups, not email strings, to permissions. Service accounts are separate from humans. Role labels above are defaults, not a fixed hardcoded privilege scheme. Permission enforcement is in §12.

## 3. Information architecture and navigation

### 3.1 Configurable navigation

FR-NAV-001: A navigation designer shall let an authorized administrator create, reorder, rename, nest, enable/disable and assign icons to navigation sections. Entries can target a published architecture view, object detail, collection, knowledge article, presentation or system feature. Names and hierarchy of menus shall not determine infrastructure object containment. Menu hierarchy must be acyclic and have explicit ordering. Hiding a menu is not access revocation; every target is independently authorized. Empty/unavailable entries are hidden or show a non-disclosing unavailable state. No arbitrary script or external embed execution.

FR-NAV-002: Suggested seed structure, based on the screenshot and four example systems:

```text
Infrastructure Explorer
  Search (Ctrl+K / Cmd+K)
  Sensitive details [hidden by default]
  Overview
    All infrastructure
    Business applications
  Network & Security
    Network and VLANs
    Redundant links & failure scenarios
    Access and firewall
    Remote access (VPN)
  Servers & Platforms
    Virtualization & VMs
    PostgreSQL
    Object storage (S3)
    1C Server
    Backup architecture
  Cloud & Continuity
    Cloud architecture
    Data Center & DR
  Business Systems
    Jira Data Center
    Digital Banking
    Payment Processing
  Knowledge
    Documentation
    Object library
    Technical debt & risks
  Design (authorized users only)
    Architecture builder
    Object builder / hierarchy
    Object type designer
    Relationship designer
    Presentation builder
    Review & publishing
  Administration (authorized users only)
    Workspaces / navigation / permissions / audit / import-export
```

FR-NAV-003: Provide breadcrumbs and back/forward navigation, deep links to authorized views and objects, restore parent zoom/pan/selection on drill-up, and keep search results consistent with current revision and access. Deep links shall never embed sensitive field values. History and direct URL requests must apply the same policy as UI navigation.

### 3.2 Screen contract

| Screen | Main elements | Primary actions |
|---|---|---|
| Portfolio | Search, menu, category cards, model counts, recently reviewed views | Open view, search, start presentation |
| Architecture viewer | Toolbar, dotted canvas, categories, nodes/edges, details panel | Select, filter, zoom/pan, drill down, documentation |
| Object catalog | Search, hierarchy, filters, table, selected object | Create, edit, move, reuse, clone, where-used |
| Object detail | General, technical attributes, internal view, relations, docs, risks, history | Edit permitted draft, open own diagram, request review |
| Builder | Object library left, canvas center, inspector right, toolbar | Create/reuse, drag, connect, arrange, validate, save |
| Type designer | Type list, attribute schema, rules, preview | Add/edit type, validate migration, publish schema |
| Relationship designer | Type rules, protocol metadata, graph/list | Create/edit direction and semantics, where-used |
| Review queue | Diff, impact, warnings, ownership, comment | Approve/publish, return, withdraw |
| Presenter | Full-screen diagram, chapter navigation, optional notes | Next/back, drill-down, reset scenario, safe export |
| Admin | Navigation tree, workspace access, classifications, audit | Manage configuration, review logs |

FR-NAV-004: Global search Ctrl+K/Cmd+K shall be keyboard-accessible and index only authorized object titles, IDs, aliases, types, diagram titles, approved nonrestricted attribute values and permitted documentation text. Filters: workspace, type, environment, owner, category, lifecycle, review status. Search must not expose restricted result counts, snippets, autocomplete, hidden references or documents. Results indicate published/draft only when user has access. A result opens the correct object or version. Clear search on sensitive mode exit as necessary.

## 4. Canonical domain model and invariants

### 4.1 Distinct concepts

- **Object type:** reusable schema such as Application, VM, Database, Service, Network, Firewall, API, Storage, User Group, Backup Repository, Logical Zone or custom type.
- **Object:** actual or planned infrastructure entity; unique immutable ID; canonical identity, not a diagram shape. Distinguish real instance from logical module and template; examples are not independently deployed services unless documented.
- **Containment hierarchy:** one proposed canonical parent per object (nullable root), defining ownership/structure and drill-down scope. Not the same as dependencies or workspace/navigation grouping.
- **Relationship:** canonical directed semantic fact connecting two objects. `DEPENDS_ON` and `SENDS_TO` have different semantics; communication direction does not imply failure dependency.
- **Architecture view:** named projection of objects and relationships for an audience and purpose. Multiple views may depict the same underlying model.
- **View node:** one object occurrence with view-specific position, size and optional permitted display alias. Not an object copy.
- **View edge:** visual reference to an actual relationship between the selected occurrences of its endpoints. Route, color and label position may vary by view. A layout-only connector may be explicitly decorative and never imply a model dependency.
- **Group/zone:** visual rectangle or container; may be purely presentational; does not automatically change canonical parent or permissions.
- **Presentation:** ordered references to authorized released views, optionally frozen; presenter notes separate from canonical object data.

### 4.2 Logical data entities (P, not final physical schema)

| Entity | Essential fields and constraints |
|---|---|
| Workspace | UUID, key, name, classification, lifecycle; scoped memberships |
| ObjectType | UUID, key, name, icon, category, schema version, allowed parent/child types; active/deprecated |
| AttributeDefinition | UUID, type ID, stable key, label, datatype, required, default, constraints, sensitivity, order, searchable flag |
| Object | UUID, human-readable stable key, type ID, workspace ID, canonical parent ID, owner/team, environment, classification, lifecycle, current revision, timestamps |
| ObjectRevision | UUID, object ID, revision number, title, description, attributes with schema version, effective content, author, review date, immutable on publication |
| RelationshipType | UUID, semantic key, directedness, allowed endpoint types, attribute schema, default flow style, dependency role eligibility |
| Relationship | UUID, source/target object IDs, type ID, owner/workspace, lifecycle, current revision; unique business key if defined |
| RelationshipRevision | UUID, relation ID, revision, direction semantics, protocol, port(s), purpose, frequency, criticality, data classification, evidence, review date |
| ArchitectureView | UUID, workspace, kind (overview/internal/custom), owner, subject object ID for internal view, classification, title, lifecycle |
| ViewRevision | UUID, view ID, revision, object/relationship revision bindings or draft references, layout config, author, published time |
| ViewNode | UUID, view revision ID, object ID/revision binding, x/y, width/height, icon override, display alias, group ID |
| ViewEdge | UUID, view revision ID, relation ID/revision binding, source/target node IDs, routing/style/label metadata |
| ViewGroup | UUID, view revision ID, title, bounds, optional parent group, theme |
| Release | UUID, consistent manifest of selected immutable object/relationship/view/schema/doc revisions, published by/at, note |
| DependencyRule | UUID, dependent object, version, required groups and quorum, optional capabilities, evaluation semantics |
| Scenario | UUID, title, release/view scope, assumed failure set, dependency rule version, author, expected result, notes |
| Document / DocumentVersion | UUID, owner object or view, title, classification, type, version, content/blob key, checksum, scan state, timestamps |
| Risk / RecoveryNote | UUID, related object/relation/view, title, description, severity/assumption, owner, state, review date, evidence |
| Presentation / PresentationRevision | UUID, sequence of view/release references, notes, owner, classification, version |
| NavigationSection / Entry | UUID, parent entry, target type/id, ordering, icon, enabled, scope |
| PermissionGrant | UUID, subject/group, role or action, scope, constraints, expiry; policy revision |
| AuditEvent | UUID, actor, action, target, scope, time, outcome, changed field identifiers/redacted diff, correlation ID |
| ExternalReference | UUID, source system, external stable ID, owner, last observed timestamp, mapping/authority; future integration |

Use FK constraints, unique IDs, indexes, transactions and optimistic version tokens. All scoped references must be validated server-side. Typed custom attributes may use JSONB with schema-version validation and targeted indexes; avoid unconstrained JSON for identity, authorization, lifecycle, hierarchy and relationship endpoints. Store references as IDs, not duplicated attributes or names. Proposed relationship duplicate key: source + target + type + optional channel identifier; different valid protocols/channels are allowed. No accidental reverse duplicate for undirected types. For graph edges, direction is explicit; never infer from coordinates.

```mermaid
erDiagram
  WORKSPACE ||--o{ OBJECT : owns
  OBJECT_TYPE ||--o{ OBJECT : classifies
  OBJECT_TYPE ||--o{ ATTRIBUTE_DEFINITION : defines
  OBJECT ||--o{ OBJECT : contains
  OBJECT ||--o{ OBJECT_REVISION : versions
  OBJECT ||--o{ RELATIONSHIP : source
  OBJECT ||--o{ RELATIONSHIP : target
  RELATIONSHIP_TYPE ||--o{ RELATIONSHIP : classifies
  RELATIONSHIP ||--o{ RELATIONSHIP_REVISION : versions
  ARCHITECTURE_VIEW ||--o{ VIEW_REVISION : versions
  VIEW_REVISION ||--o{ VIEW_NODE : displays
  OBJECT ||--o{ VIEW_NODE : referenced_by
  VIEW_REVISION ||--o{ VIEW_EDGE : displays
  RELATIONSHIP ||--o{ VIEW_EDGE : referenced_by
  OBJECT ||--o{ DOCUMENT : documented_by
  RELEASE ||--o{ RELEASE_ITEM : pins
```

### 4.3 Hard invariants (P)

BR-001: Object UUID remains unchanged on rename, move and edit; never recycle identifiers. Distinguish display title from stable key. Warn about similar name/type/environment/external ID; do not assume same name equals same object. External identity mapping is unique per source and scope.

BR-002: Containment is a forest; one canonical parent; no self-parent or ancestor cycle, including concurrent move requests. Referential edges can be cyclic but must not cause unbounded traversal. Reference reuse does not create another containment parent. Access scope of a move and all descendants must be validated; reject unsafe permission/classification changes or require explicit reviewed migration.

BR-003: Views are projections, not sources of truth. Removing a node removes its local incident visual edges only, never deletes the canonical object or relationship. Explicit archive/relation retirement requires separate permission and impact review.

BR-004: Published revisions are immutable. Current working records and drafts can change; released views bind to explicit immutable revisions. Current authorization and sensitivity apply to historical records too. Historical fidelity does not override current restrictions or legally required redaction.

BR-005: For every view edge, both endpoint occurrences are in that view, and their object IDs match canonical relationship endpoints (reversed only when permitted by its semantics). No dangling edges, no orphan view nodes.

BR-006: Internal view for object X contains authorized direct child objects of X only (and explicit presentational groups/notes). No peer, parent or external object is shown as an internal service. External dependencies appear in the separate Dependencies tab or an explicitly opened context/custom view. Drill-down recursively opens child-owned views. A custom cross-system view may contain reused external references, clearly labeled. If no children/view, show a meaningful empty state and authorized create action.

BR-007: All publishing, mutations, reads, exports and search results are authorization checked. Denied sensitive fields must never be shipped in a hidden DOM property, browser state, accessibility label, API payload or downloadable asset.

BR-008: Architecture and simulation do not perform any real infrastructure operations. No green health or simulated traffic can masquerade as telemetry.

## 5. End-to-end business and user processes

### P-01. Initial setup

1. Admin establishes workspace(s), authorized roles/groups and initial classifications. Configure navigation and visual defaults.
2. Catalog administrator creates or enables seed object types and relationship types. Defines required attributes, allowed child/parent types, sensitivity and diagram styles.
3. Authorized editor imports or creates seed objects (synthetic for development). Assigns owner, environment, lifecycle, source and review date. Review duplicate candidates; reuse if same real-world instance.
4. Build first portfolio and subsystem views; validate and publish. Readers see only published and authorized content.
5. Owner periodically reviews architecture accuracy. Changes generate new revisions and optionally notify affected owners after commit.

### P-02. Create an object type

Actor: Catalog admin. Preconditions: create type permission; stable unique type key. Open Object Type Designer → New type → define name, icon, visual category, description, allowed parent/child types, attribute definitions and validators → preview form and sample card → save draft → validate → publish. A schema version is immutable after publication. Changing a required attribute/type on existing objects requires impact report, migration/default or explicit remediation; cannot silently drop historical data. Retire a type only after active records are migrated or maintained as read-only legacy. Existing drafts show schema mismatch and must be reconciled before publish. No user-supplied executable validators.

### P-03. Create a new object

Actor: scoped editor. Trigger: Object Library > New, Add child in hierarchy, or Create new in builder.

1. Select workspace and type; choose canonical parent or root. If invoked from an internal view, parent is fixed to its subject unless the user explicitly opens a different view.
2. Enter title, required typed attributes, owner, environment, description, sensitivity, source and review date. UI renders form from schema. Preview display card.
3. Search existing candidates by ID, external ID, name/type/environment. Choose Reuse (P-04) for same instance, or confirm a genuinely distinct object. Unique constraints enforced server-side.
4. Save object draft. Assign stable ID on server. If requested from a builder, create object and node placement atomically or explicitly preserve a named recoverable draft if placement fails; never create duplicate objects on retry.
5. Optional: create internal child objects and define relationships. Add documentation. Use review/validation.
6. Publication: validate type, scope, required attributes, parent compatibility, owner, references and current versions. Publish authorized revisions. The object is now reusable in other authorized published views. Draft objects may be reused in eligible drafts only; they cannot leak into a published view without inclusion in the approved release.

Failure paths: validation errors retain form input; conflict shows current state and draft changes; unauthorized parent returns non-disclosing denial; network timeout queries operation result using idempotency key. Cancel before save creates nothing; cancel after save leaves recoverable object draft, clearly identified.

### P-04. Reuse an existing object

1. In builder select Add existing object or drag library search result into canvas. Catalog lists only objects visible to editor and permitted for reuse in target workspace.
2. Show stable ID, type, source workspace, owner, environment, classification and revision. Preview object information. Distinguish same-name records.
3. Confirm placement. Store a new ViewNode referencing existing Object ID. Do not copy attributes, owner, parent, documentation or internal diagram. Default one occurrence per view; intentional repeated occurrence is supported only by explicit duplicate-placement action, not duplicate object creation (proposed).
4. Offer existing compatible relationships where both endpoints are present and user can use them. Add selected relationship as view edge; do not auto-add unrelated edges or infer relationships.
5. Reused node displays reference indicator and Where Used. Click Detailed View resolves the canonical object's own internal view (or matching authorized snapshot), regardless of which diagram it was reused in.
6. Rename/edit canonical object only via explicit Edit object action with object permission. Layout/alias edits are local. Update appears in working/latest-reference views; already published snapshots remain unchanged until new release. Display "newer revision available" and impacted views where authorized.
7. Remove from this view deletes occurrence and its incident view edges only. Other views and canonical object remain.

Example: `OBJ-AD-001` represents one illustrative shared directory service. Jira and Digital Banking use the same object reference; both show its canonical ID. Changing its description once updates working references; releasing a new revision explicitly updates selected published maps. If a reader lacks directory visibility, do not expose its name, port, relation or counts indirectly. Use generic omission or redacted placeholder only where existence is permitted.

### P-05. Clone / templates

Clone is not reuse. User selects source, chooses target workspace/parent, new name, unique instance identity and whether to include permitted attributes. Show source sensitivity, never lower it automatically. Exclude external identifiers, credentials, current status, audit history, ownership grants and review approval by default. Proposed MVP clone is shallow: no children/relations/docs copied automatically. A reusable **object template** describes default structure/attributes but is not a real object. Deep template instantiation is a later enhancement (or approved extension): preview mapping, new IDs for cloned children, remap internal edges, explicitly choose which external links remain shared, commit atomically. Do not silently clone full infrastructure.

### P-06. Build a new diagram (complete editor flow)

Preconditions: editor access to target workspace and view creation; types available. Trigger: Architecture Builder > New diagram.

1. Choose purpose: system overview, object internal architecture, dependency view, network, data flow, security, backup/DR, presentation/custom. Enter title, description, owner, workspace, intended audience/classification and optional subject object. Select blank canvas or approved layout preset. For internal view, subject required and one designated default internal view per object in MVP; additional alternate views may be created as custom views. Existing internal view opens for edit rather than silently duplicating.
2. Create draft and open three-pane editor. Left panel: tabs Existing objects, Create new, Groups/notes, Templates; searchable catalog + hierarchy. Center: dotted canvas, zoom/pan, minimap, fit, keyboard controls. Right inspector: selected node/edge/group or view settings. Toolbar: select, pan, connect, group, align, layout, undo/redo, save, validate, preview, publish/request review.
3. Drag authorized existing object onto canvas, click Add existing or choose keyboard placement. Create new via P-03 if not found. For internal views, offer subject's direct children only; a new child can be created in place. Dragging visual cards into groups changes only layout, not containment.
4. Position/resize nodes, align/distribute, configure grid snapping and optional automatic layout. Collapsible visual groups for access/app/data/security etc. Grouping does not set ownership or access. Manual edits saved separately from object facts. Prevent accidental overlap where feasible; user can override layout.
5. Connect two object cards using connection handles or keyboard-accessible source/target dialog. If authorized canonical relation exists, offer reuse. Otherwise choose relationship type, direction, protocol, optional ports, purpose, dependency role, data classification, flow style; validate endpoint types and scope. New relation is a canonical draft record, not only a line. Separate visual appearance from semantics. If no permission to create relationship, request owner or reuse authorized existing; do not create a fake dependency.
6. Add group labels and annotations, link permitted documentation. Configure visible fields and legend; no view can lower object/field sensitivity. Set default zoom and flow category filters, optional presentation notes and scenario references.
7. Save draft. Autosave proposed for persisted layout changes with clear saved/saving/conflict indicator; save on explicit action too. Local undo/redo applies layout/placement commands, not destructive canonical data actions. Refresh after save recovers exact draft state. If unsaved changes exist, confirm before leaving. No secret data in localStorage; offline draft caching deferred pending security review.
8. Validate: unique title/key where required; valid refs/endpoints, no unresolved/archived active objects, required fields, compatible relationship types, classification, ownership, valid internal scope, hierarchy cycles, missing review, outdated binding, layout readability warnings. Blocking errors prevent publication; warnings require acknowledgement according to policy. Show affected objects/views and correction links.
9. Preview as reader/presentation using authorized published-like projection; permission simulation never grants elevated access. Preview failure scenario with labeled assumptions. Review diffs and affected references.
10. Request review or Publish directly if policy permits. Review/approval checks versions and grants again at commit. Publish a consistent revision manifest atomically. Do not expose partially released objects/relationships. Readers see previous release until commit; failed publish preserves draft and previous release. Release note and audit are mandatory. Link new view to permitted menu section through navigation admin if desired. Copy authorized internal link.
11. After publication: read mode, clone view (layout only), create draft revision, present, export allowed snapshot, archive with impact review. Any future canonical data change is visible in draft updates and release impact reports, not a silent mutation of the released snapshot.

```mermaid
flowchart TD
  A[Create diagram draft] --> B[Choose view type and scope]
  B --> C{Object exists?}
  C -->|Yes| D[Reuse canonical reference]
  C -->|No| E[Create object draft]
  D --> F[Place and arrange nodes]
  E --> F
  F --> G[Reuse or create relationships]
  G --> H[Configure styles and documentation]
  H --> I[Save and validate draft]
  I --> J{Blocking error?}
  J -->|Yes| F
  J -->|No| K[Preview and review]
  K --> L{Approved and current?}
  L -->|No| I
  L -->|Yes| M[Atomic publication]
  M --> N[Explore or present]
```

### P-07. Hierarchy management and internal detail

Tree shows canonical parent-child structure with lazy expansion, filters and search. User chooses an object → expand direct children, open object information, or Detailed View. Creating a child from tree/internal builder assigns canonical parent. Move opens target parent selector, previews descendants, views, classification/access impact and type compatibility; checks cycles transactionally. A move is not a view placement. Existing released snapshots retain old structure unless current authorization restricts them. Draft internal views that contain now-invalid children must be flagged for correction and blocked from new publication. Root objects can be moved if policy permits. Delete/retire parent with children requires explicit reparent/archive plan; never cascade silently. Reused external references are shown in Where Used/Dependencies (or in separate navigation collections), not as duplicate canonical children.

Example: Jira Data Center → Jira Node 01 → Tomcat, Jira application, Lucene, Marketplace runtime, Local home; Jira application → Workflow engine, REST API. Node 02 is a distinct sibling; Nginx/PostgreSQL are separate objects. Clicking Node 01 opens only Node 01's direct child view. Clicking Jira application then opens its own direct child view. An object with no children shows empty internal view and can still have external connections. Back returns to previous selected Node 01 and canvas transform. Authorized users may navigate explicitly to external PostgreSQL via Dependencies.

### P-08. Documentation and knowledge

Editor adds Markdown/rich text (sanitized), safe internal document links or approved uploaded files to an object/view. Include title, category (HLD, LLD, runbook, SOP, integration, DR, troubleshooting, architecture decision), classification, owner, revision and review date. Upload enters Quarantined/Scanning → Available or Rejected; no download before pass. Update creates revision. Viewer reads permitted knowledge, search returns authorized excerpts, downloads checked at request. Documentation link is not permission grant. Operational runbooks are documentation only; no executable terminal or one-click commands. Risks/technical debt are simple knowledge records with owner, severity, rationale, mitigation, review/status, not an incident workflow. Backup/DR records describe modeled policy, RPO/RTO (unknown permitted), recovery steps, dependencies and source; never fabricate verified targets.

### P-09. Presentation flow

Presenter chooses authorized released diagrams, arranges chapters, adds notes and optional preconfigured scenarios, selects initial zoom/legend/animation controls. Save draft then release a pinned presentation manifest. Start full-screen; hide editor and sensitive values by default; support next/back, keyboard controls, drill down, return, reset simulation and pause motion. Presenters can navigate only currently authorized content even if snapshot was previously accessible. Live status hidden by default. Safe image export and sanitized internal presentation link; no anonymous/public links. Printed/exported views include title, release date/revision, classification and simulation label where applicable. No secrets or concealed DOM fields in export. Static PNG export cannot preserve motion; interactive internal link is preferred.

### P-10. Update, review, retire and restore

Change object opens working revision based on current version. Show Where Used and impact (authorized only). Save, review and publish updated object and selected view releases. Other released views retain pins and show available update where permitted. Reject stale writes using revision token and resolve diff; no last-write-wins for semantic data. Review due date/overdue badge means documentation freshness, not service health. Owners can reaffirm accuracy with audited timestamp/source. Archive object only after checking active children, draft/current references and relationships; block if active use unless explicit coordinated remediation/retirement plan approved. Historical releases remain intact and current access applies. Restore by authorized lifecycle transition/new revision; rollback creates a new audited release from prior versions, never erases history. Hard delete only according to approved retention/security policy; until decided, no normal hard-delete UI.

## 6. Functional requirements catalogue

All requirements below are proposed MVP unless explicitly deferred. Section 5 defines the full workflows; this catalogue provides stable implementation and QA identifiers. Each requirement must have positive and negative tests as applicable. `E` denotes the core behavior already explicitly requested; its detailed implementation remains proposed.

| ID | Capability | Normative requirement | Acceptance evidence |
|---|---|---|---|
| FR-OBJ-001 | Object types | Admin can configure typed schemas, visual defaults and allowed containment without code changes. | Create custom type, publish, create valid instance; reject incompatible attribute. |
| FR-OBJ-002 | Object registry (E) | Create, view and revise canonical objects with immutable IDs. | New object appears in authorized library, edit retains ID. |
| FR-OBJ-003 | Custom attributes | Support text, integer, decimal, boolean, date/time, enum, URL, multi-select, typed object reference; mandatory/optional, validation, classification. | Type-driven form and server validation agree; invalid input rejected. |
| FR-OBJ-004 | Reuse (E) | Reference same canonical object in several diagrams. | Same object ID, independent layouts, no duplicate record. |
| FR-OBJ-005 | Clone | Create separate instance from approved attributes; show excluded data and provenance. | New UUID; original unaffected; secrets/grants absent. |
| FR-OBJ-006 | Where Used | Show authorized view placements, related objects and released revision usage. | Removing placement changes only that view; restricted usage undisclosed. |
| FR-OBJ-007 | Hierarchy (E) | Support nested typed objects, safe create/move and lazy expand. | Move updates working tree; cycle rejected even concurrently. |
| FR-OBJ-008 | Lifecycle | Track draft/published/retired state and review metadata; distinguish planned/live/decommissioned architecture lifecycle from runtime health. | Retired record excluded from new active publication; history retained. |
| FR-OBJ-009 | Internal architecture (E) | Open only selected object's direct-child diagram and its edges in a separate view. | Jira Node 01 opens own components only; back restores selection. |
| FR-OBJ-010 | Sources | Record provenance (manual, import, future sync), last review and ownership, optional external IDs. | Source and date visible; unknown data is not invented. |
| FR-REL-001 | Relationship schema | Admin defines allowed source/target types, semantic direction, attributes and visual defaults. | Invalid endpoint combination rejected. |
| FR-REL-002 | Relationship registry | Authorized editor creates/reuses semantic relationships with stable IDs. | Multiple diagrams reuse same relationship revision. |
| FR-REL-003 | Dependency separation | Record dependency predicates separately from communication facts and graphical connectors. | Reverse flow alone never causes failure propagation. |
| FR-REL-004 | Relation metadata | Support protocol, port/range, direction, purpose, data category, frequency, redundancy, criticality, owner, notes and review. | Valid data saved; hidden values never leak via edge label. |
| FR-REL-005 | Retirement | Preview relation usage and retire only through explicit coordinated operation. | Removing edge does not retire relation; active use protected. |
| FR-VIEW-001 | Create diagram (E) | Blank or preset creation with title, scope, owner, purpose and audience. | Editor creates new persisted draft without code. |
| FR-VIEW-002 | Place/create/reuse | Add permitted object via drag/drop, click or keyboard. | Create/reuse flow records canonical ID and placement correctly. |
| FR-VIEW-003 | Graphical connections | Draw/reuse relations with valid endpoints and direction; optional decorative connector labeled as such. | Edge points to relation; incompatible endpoints rejected. |
| FR-VIEW-004 | Arrange | Move, resize, align, distribute, snap, group, automatic layout and local undo/redo. | Layout saved independently of object data. |
| FR-VIEW-005 | Presentation styling | Configure category colors, icons, edge style, label visibility, animation speed and default zoom. | Styling persists, can be reset, cannot override sensitivity. |
| FR-VIEW-006 | Save/validate | Preserve draft, report validation errors/warnings and stale versions. | Reload restores saved positions; publish blocked by hard error. |
| FR-VIEW-007 | Publish | Release immutable, consistent view and referenced revisions under policy. | Concurrent change rejects stale publish; previous release unchanged. |
| FR-VIEW-008 | View revision | Compare, create draft from previous release, restore through new revision. | Historical snapshot remains reproducible and policy-filtered. |
| FR-VIEW-009 | Copy view | Clone layout/placements/edges using existing canonical objects; no implicit object copies. | New view ID, same object IDs. |
| FR-VIEW-010 | Viewer | Zoom/pan, fit, search in view, focus, category filters, minimap and drill-down. | Navigation retained; filtering does not change model. |
| FR-VIEW-011 | Inspector | Show object facts, source, docs, internal view, relations and usage according to authorization. | Click each node, correct information and permitted actions. |
| FR-VIEW-012 | Logical flow animation | Neon curves, moving particles, selectable categories and pause/reduced-motion behavior. | No monitoring call; static readable fallback. |
| FR-NAV-001–004 | Navigation and search | Implement §3. | Create section and menu item; search respects permissions. |
| FR-DOC-001 | Knowledge | Attach/version classified docs and links to object/view. | Authorized reader can open; unauthorized download denied. |
| FR-DOC-002 | Operational information | Document procedures, recovery plans, technical debt, assumptions and review dates. | Present read-only descriptions; no command execution. |
| FR-DOC-003 | Attachment safety | Validate size/type, quarantine/scan, sanitize previews, authorize download. | Rejected/infected file never available; test with harmless scanner fixture. |
| FR-PRES-001 | Presentation | Create named ordered collection of authorized diagrams with notes. | Launch full screen; next/back and drill-down work. |
| FR-PRES-002 | Safe presentation | Default hide sensitive details; stop/reset simulation; show title, version and context. | No restricted values in renderer or export. |
| FR-PRES-003 | Export | Export authorized sanitized diagram as PNG/SVG and versioned model JSON; reauthorize. | File contains no prohibited data; import validated. |
| FR-SIM-001 | Isolated simulation | Select modeled component failures, evaluate dependency rules without contacting systems. | Baseline restored on reset; no writes to production or canonical health. |
| FR-SIM-002 | Scenario builder | Save named scenarios with failure set, release, assumptions and notes. | Replay against pinned model yields same result. |
| FR-SIM-003 | Impact reasoning | Display direct/indirect impact, alternate paths, insufficient data and rule explanation. | Redundant nodes and shared DB example match configured rules. |
| FR-SEC-001 | Access | Enforce server-side action, resource, scope and sensitivity rules. | Direct API unauthorized requests return no protected data. |
| FR-SEC-002 | Sensitive mode | Implement §12.3 toggle as explicit request for authorized reveal, not authorization itself. | Hidden content absent from response; unauthorized reveal rejected. |
| FR-SEC-003 | Audit | Record security/semantic/publication actions, preserve history. | Audit query shows actor, event, outcome, versions and reason without secrets. |
| FR-IMP-001 | Import/export | Dry-run versioned JSON, preview mappings/conflicts, commit safely. | Replay idempotent; invalid refs rejected; no partial model on failed atomic import. |
| FR-ADM-001 | Administration | Configure workspaces, grants, classifications, schemas, menu, presentation policies. | Changes audited and enforced without code changes. |
| FR-ADM-002 | Review | Review due/overdue queue and impact report; configurable reminder mechanism later. | Review does not fabricate monitored health; ownership visible. |
| FR-MON-001 (F) | Optional live status | Authorized read-only adapter supplies freshness, source, state and observed time. | No adapter means architecture still works; unknown/stale never green. |

## 7. Visual system and interaction design

### 7.1 Reference-driven styling

Preserve V4's distinctive visual language, based on the video and screenshot: dark navy workspace, subtle radial gradient/dot-grid, translucent grouped regions, luminous category-colored outlines, recognizable component icons, readable title/subtitle, compact details panel, and gently moving light particles along curved directed paths. The uploaded HTML is a visual reference, not production code or a source of permissions/business data. No vendor branding from the reference needs to be reproduced.

| Style token (proposed) | Meaning | Initial color |
|---|---|---|
| Network/access | HTTPS, TCP, links | #7DAEFF |
| Application/API | application interaction | #45E7FF |
| Data/storage | SQL, file, storage | #4EE7B5 |
| Identity/security | SSO, LDAP, access | #BC96FF |
| Integration/event | messages/integration | #FF82D9 |
| Backup/recovery | snapshots/replication | #FFCC70 |
| Observability/auxiliary | optional monitoring paths | #9AAFFF |
| Simulation failure | assumed failed path/object | red with label/icon/dash |
| Simulation impact | inferred degraded/impacted | amber/violet with explicit label |

FR-VIS-001: Color in default Architecture Mode communicates type/flow category, not runtime health. No universal green Healthy label. Use metadata such as object type, environment and review date. Flow animation indicates modeled direction only; show persistent legend "Logical data flows — not live traffic". Static and animated versions convey the same semantic relationship.

FR-VIS-002: Nodes support compact/expanded representations, icon, title, type, optional approved subtitle, selection glow, reference indicator and detail action. Use semantic text for status; color alone is insufficient. Edge hover/click reveals authorized metadata; selection highlights relevant edges, dims unrelated paths without hiding facts. Category filters toggle visibility locally without mutating the model.

FR-VIS-003: Pan, wheel/pinch zoom where applicable, zoom buttons, fit, minimap, focus, keyboard selection and breadcrumb/back. Desktop-first responsive viewer; builder desktop supported. Details panel can collapse for presentation. No essential actions depend solely on drag/drop or hover; keyboard alternatives required.

FR-VIS-004: Respect reduced-motion preference and manual pause. Cap visible particles/animations using viewport culling and adaptive rendering. Do not animate offscreen/hidden edges. Show direction and category even when animations are paused. Dense diagrams support filtering, grouping, collapse/expand and zoom-dependent labels. Large graphs require benchmark before adopting any rendering strategy.

### 7.2 Modes

| Mode | Default | Rules |
|---|---|---|
| Architecture | Yes | All authorized model facts; no monitoring requirement or implied availability. |
| Simulation | Explicit | Clearly labeled hypothetical failures and calculated impact, isolated session state. |
| Live status | Future/optional | Only when configured and authorized; source/time/freshness; actual traffic only with validated telemetry. |

Switch mode must not modify objects/relations or reuse simulation labels as real status. Turning off simulation restores normal architecture. If live status is unavailable, preserve normal view and indicate unavailable/unknown, not simulated health.

## 8. Dependency and simulation engine (P)

Purpose: illustrate modeled resilience and communicate architecture, not predict actual incident outcomes or trigger failover. Scope: deterministic in-memory computation on authorized released graph and explicit dependency rules. No SSH, ICMP, SNMP, SQL, REST calls to infrastructure; no actual state mutation. Scenarios and notes can be persisted separately. User may simulate multiple failures. Results are labeled assumptions, not service guarantees.

### 8.1 Rule model

- An object can have one or more required groups of providers; groups combined by AND, providers within a group meet ALL, ANY or minimum-count (`k-of-n`) rule. Optional providers degrade specified capability instead of failing entire object. Rules include scope, owner, description and version. A provider may be an explicit link/channel object to model network redundancy.
- Evaluate provider availability independently of visual arrow direction. Explicitly distinguish component failure, dependency unavailable, loss of redundancy, optional capability loss, not evaluated, and incomplete/unknown model.
- Proposed baseline simulation: all modeled objects available unless selected as failed or marked unknown by scenario. Label "assumed baseline". An object with no dependency rule can be directly failed, but absence of documented dependency is not proof of real resilience.
- Rules cannot infer dependency from co-location, containment or a communication link. Child failure affects parent only through configured rule. Cross-level propagation uses canonical IDs and rules, not node placement; one failed shared object has one logical state wherever shown. In an isolated detail view, external impact is summarized only if authorized and opened through a dedicated impact/context view, not injected as external internal-service cards.

### 8.2 Algorithm contract

1. Resolve a consistent release graph (objects, explicit rules and relationship revisions), bounded scope and initial failure set. Record version and assumption set.
2. Validate rules: referenced provider IDs, distinct providers, quorum within bounds, compatible scope, no meaningless self-dependency. Dependency cycles flagged during validation; proposed MVP blocks cyclic *hard dependency rule graphs* for publishing simulation rules until explicitly modeled by a validated algorithm. Ordinary communication cycles remain allowed. This conservative limitation avoids misleading results.
3. Evaluate dependency graph in topological order; directly failed providers become unavailable. If any required group cannot satisfy quorum, dependent becomes impacted/unavailable; if quorum satisfied but providers are missing, mark redundancy degraded. Unknown provider states yield Unknown when outcome cannot be determined; if enough known available providers meet quorum, availability can still be established for that group. Optional loss marks degraded. Record rule evidence and reason path.
4. Render node/edge overlays, affected capability/service list, unaffected objects, not evaluated and unknown results separately. Do not disclose restricted IDs, names, exact counts or paths. If a rule cannot be evaluated within authorized scope, display "impact cannot be fully assessed" rather than assuming healthy. Access decisions precede serialization; internal evaluation of hidden dependencies requires approved security policy (OQ-05).
5. Reset or close removes session overlays. Saved scenario stores assumed failures and release reference; replay uses identical model, not mutable latest values. Changed model requires explicit rerun/new revision.

### 8.3 Sample scenarios (synthetic)

```text
Jira access service = Nginx AND (Jira Node 01 OR Jira Node 02)
                     AND PostgreSQL AND Shared NFS
Jira Node 01 = Tomcat 01 AND Jira runtime 01
Jira Node 02 = Tomcat 02 AND Jira runtime 02
```

These are illustrative simplifications, not a verified Jira architecture, SLA or failover guarantee.

| Failure input | Expected simulated outcome |
|---|---|
| Node 01 only | Node 01 failed; Jira access remains assumed available with degraded redundancy. |
| Both application nodes | Jira access impacted/unavailable. |
| Shared PostgreSQL | Jira access impacted/unavailable; other objects reflect only explicit rules. |
| Tomcat 01 | Node 01 impacted; redundant service remains available if other required providers satisfied. |
| Optional SMTP capability | Jira core availability retained; notification capability degraded if explicitly modeled. |
| Unknown provider, no alternative | Dependent evaluation unknown, not healthy. |
| Shared AD object in multiple views | Same canonical simulated failure; affected dependents only if explicit authentication rule requires it. |
| Redundant channel A | Channel B satisfies quorum; redundancy degraded; route shown based on modeled topology. |

## 9. Data lifecycle, draft consistency and publication (P)

### 9.1 States and transitions

| Record | States | Transition rules |
|---|---|---|
| Object/relationship | Draft, Published, Retired | Save draft; review/publish consistent revision; retire only with impact resolution; restore via new authorized revision. Existing published revision remains readable while edit draft exists. |
| Diagram/presentation | Draft, In Review, Published, Archived | Editor saves draft → submits (if required) → reviewer publishes or returns → new draft from published; withdrawal returns to Draft; archive blocks new use, preserves release. |
| Type schema | Draft, Published, Deprecated | Version schema; validate migrations; deprecated unavailable for new instances by default. |
| Document version | Quarantined, Available, Rejected, Archived | Scan then make available; rejected cannot download; revision and security rules apply. |
| Review record | Pending, Approved, Returned, Withdrawn | Bind approval to exact revision/manifest; changes invalidate approval. |

Avoid one status field conflating real infrastructure deployment lifecycle and document editorial state. A planned object may be published as a documented design; a live object may have a pending documentation draft.

### 9.2 Publication strategy

Options: A) all views reference latest published data, simpler but historical presentation changes silently; B) freeze entire architecture per release, strong historical fidelity but additional snapshot management; C) **recommended hybrid**: editable working views refer to current working/published object revisions explicitly, while released views/presentations pin immutable revisions. Use manifest referencing revision IDs, not independent copied canonical objects. A single transaction creates release + pins + moves published pointer + audit event. Keep manifest referentially complete (including child view navigation mapping if presented). When an object revision is newer than a pinned one, users see an authorized update indicator and can rebase/create new draft; no automatic republish. Current permissions/classification still govern snapshots. Confirm policy OQ-02 before committing production lifecycle behavior.

### 9.3 Concurrency and errors

All semantic writes carry expected version (ETag or explicit revision). Conflict returns current authorized version and reason; no blind overwrite. Concurrent create, move, relation create and publish must preserve uniqueness and acyclic hierarchy through transaction isolation/locking. Save layout may merge explicitly nonconflicting independent changes only if deterministic; MVP may reject and present reload/compare instead. Idempotency keys scoped to authenticated actor, operation and resource for consequential creates/imports/publishes; same key + different payload rejected. Timeout is unknown outcome: query operation status, then retry with same key. A committed publication remains committed if notification fails; retry notification separately. No partial release. Audit and state commit in same transaction for material changes. Return non-sensitive correlation ID on error.

## 10. Knowledge, search and data exchange

FR-KNW-001: Object and view documentation shall support structured facts, Markdown content (sanitized rendering), links and versioned file uploads. Markdown never runs scripts. Avoid automatically fetching arbitrary URLs/remote previews. Allowlist safe internal URL schemes/domains where configured, block executable URL schemes and open external links safely. Documentation access independent of visibility of node on canvas.

FR-KNW-002: Search proposed PostgreSQL full-text + indexed stable IDs, names, aliases and permitted fields for MVP. Search projection cannot bypass scope and current classification. Restricted documents/fields either separate protected indexing with query-time authorization or excluded from full-text entirely in MVP. On permission revocation, cached/search responses invalidated and subsequent access denied. Do not return raw highlight snippets without sanitizing and authorizing. Relevance and pagination applied to authorized result set, not leaked global counts.

FR-KNW-003: Import/export is versioned JSON model interchange, not a blind database dump. Include schemaVersion, export timestamp, object types, canonical IDs/keys, relationships, hierarchy, selected view placements and permitted revision references. Export scope visible in preview. Default sanitized, omit restricted metadata/fields/doc bodies and credentials; mark omitted dependencies as incomplete rather than silently replacing them. Production import must require permission for all affected scopes and never trust incoming grants/classification downgrade. Attachments are separately controlled; no executable code.

Import steps: upload → parse safe JSON (bounded size/depth) → schema validation → map stable IDs/external keys → preview create/update/reuse/conflicts/omissions → resolve duplicates and invalid parent/edge references → dry-run report → authorized commit with expected versions and idempotency key → audit/results. Import into draft by default, never auto-publish. Reuse existing ID only when identity confirmed. If a conflicting ID refers to a different entity, reject or explicitly remap entire reference set, not overwrite. Unknown schema version rejected with migration guidance. Atomic import for bounded MVP payload; limits configurable and decided after workload test. No automatic arbitrary network fetch or extraction of untrusted archives. JSON round-trip tests verify relationships, hierarchy and placements.

FR-KNW-004: PNG/SVG export server-authorized and sanitized (SVG scripts/events/external fetch disabled). No hidden restricted fields embedded in data attributes/comments/metadata. Screenshot/photography by an authorized viewer cannot be technically guaranteed prevented; classification banners, access policy and approved operational controls required. Export of sensitive content is a separate permission and disabled by default. Exported files are outside app revocation control; log exports and make user aware.

## 11. Proposed technical architecture and boundaries

This is a recommendation, not a locked stack. Confirm OQ-03 before production implementation. The application needs a transactional domain model and an interactive browser graph, not a distributed monitoring platform.

### 11.1 Architecture choice

| Option | Trade-off |
|---|---|
| Static HTML + JSON | Fast demo, no backend, unsuitable for multi-user authorization, concurrency, central versioning and confidential data. |
| Modular monolith + relational database | Recommended MVP: simple deployment/transactions, clear module boundaries; supports future adapters. |
| Microservices + event bus + graph DB | Higher complexity and distributed consistency cost; only revisit if workload/organizational boundaries justify. |

Proposed stack: React/TypeScript frontend, React Flow for node/edge interaction, ELK.js for optional layout, SVG/CSS animations, .NET Web API backend, PostgreSQL, Keycloak/OIDC integration, internal S3-compatible file storage (or approved protected storage), Docker Compose for development and test. Adopt approved supported versions after compatibility/license/security review; no package version is asserted here. Existing Bank deployment standards take precedence. Keep all fonts/icons/assets local. No external analytics/CDN/AI inference by default. No requirement to introduce Kafka, Kubernetes or Neo4j in MVP. Use database recursive queries/transactional hierarchy constraints; benchmark before adding closure table or specialized search/graph service.

```mermaid
flowchart LR
  U[Internal user browser] -->|HTTPS| P[Reverse proxy / app entry]
  P --> UI[React UI]
  P --> API[Backend API / policy enforcement]
  API --> ID[Approved SSO / Keycloak]
  API --> DB[(PostgreSQL)]
  API --> FS[(Protected attachment storage)]
  API --> SC[Attachment scan service]
  API --> WK[Bounded background worker if needed]
  API -. future read-only .-> CMDB[Jira Assets or other catalog]
  API -. future read-only .-> MON[Existing monitoring]
```

### 11.2 Module boundaries

1. Identity & policy: authentication, scoped grants, classification, field-level filtering, effective access.
2. Catalog: types/schema, objects, revisions, ownership, hierarchy and lookup.
3. Relationships: type rules, canonical facts, dependency rules, where-used.
4. View modeling: layout and references, draft validation, publication, rendering projections.
5. Knowledge: articles, document/attachment lifecycle, risks, recovery notes, search.
6. Presentation and navigation: configured menu, presentation manifests, export controls.
7. Simulation: deterministic evaluation with explicit inputs and authorization-safe projections; no runtime side effects.
8. Administration/audit: configuration, audit queries, review queue, operational recovery.
9. Import/export: bounded parsing, mapping, validation, idempotent commit.
10. Future adapters: interface for optional read-only CMDB/status sources; stub or disabled configuration in MVP, no external calls by default.

Enforce boundaries in application services and test dependencies. Browser is untrusted. Backend performs validation, permissions, serialization and transactions. Avoid putting policy in React state alone. For MVP server-side simulation preferred to ensure rule data and protected topology stay on trusted boundary; client renders authorized results only. Background job outbox only where necessary (scan/index/notifications); avoid premature distributed workflows.

### 11.3 Illustrative API contract (subject to review)

JSON REST under `/api/v1`, authorized at every route. Use typed DTOs and validated schema, never expose ORM entities directly. API returns only allowed fields. Pagination for list/search; deterministic sort and cursor or bounded page. Errors structured with code, safe message, field errors (authorized), correlation ID. 401 unauthenticated, 403 forbidden or 404 non-disclosing for protected resource lookup, 409 conflict/stale state, 422 validation, 429 throttled, 5xx server failure; final semantics documented with OpenAPI. GET has no mutation side effects. ETag/version checks on semantic writes. State-changing operations use audit. Use idempotency for create/publish/import.

| Method/path (proposed) | Purpose | Required authorization / behavior |
|---|---|---|
| GET /workspaces | List visible scopes | Filter by grants. |
| GET/POST /object-types | List/create draft type | Read/configure type permissions. |
| PATCH /object-types/{id} | Edit schema draft | Validate compatibility and version. |
| POST /object-types/{id}/publish | Publish schema | Catalog admin/reviewer; migration validation. |
| GET/POST /objects | Search/create object | Filter scope; create idempotent. |
| GET/PATCH /objects/{id} | Read/edit object draft | Field projection / expected version. |
| GET /objects/{id}/children | Direct children | Authorize each child and metadata. |
| POST /objects/{id}/move | Move containment | Validate parent, descendant scope, cycles, version. |
| POST /objects/{id}/clone | Shallow clone | Source read+clone, target create; safe attributes only. |
| GET /objects/{id}/where-used | Reference usages | No unauthorized view names/counts. |
| GET /objects/{id}/internal-view | Authorized own view | Resolve correct release/draft context. |
| POST /objects/{id}/retire | Lifecycle change | Impact check, explicit permission, reason. |
| GET/POST /relationship-types | Relationship schemas | Configuration grants. |
| GET/POST /relationships | List/create canonical relation | Authorize both endpoints, scope and relation type. |
| PATCH /relationships/{id} | Revise relation | Check version; no endpoint identity change without explicit reviewed replacement. |
| GET/POST /views | List/create view draft | Scoped view permissions. |
| GET /views/{id}/render | Authorized graph projection | Published default, explicit draft/revision access; no hidden fields. |
| GET/PATCH /views/{id}/draft | Load/save layout/reference changes | Draft editing and expected revision. |
| POST /views/{id}/validate | Draft validation | Safe impact report, no publish. |
| POST /views/{id}/submit | Request review | Exact revision, scoped reviewer policy. |
| POST /views/{id}/publish | Atomic publication | Current grants and exact manifest validation; idempotent. |
| GET /views/{id}/revisions | Version history | History authorization. |
| POST /views/{id}/copy | Clone view layout | Reuse same objects; destination scope checks. |
| POST /releases/{id}/restore | Restore as new release | Never mutate old release. |
| GET/POST /dependency-rules | Read/edit modeled rules | Scope and graph validation. |
| POST /simulations/evaluate | Calculate scenario | Authorized release and failure IDs; read-only model. |
| GET/POST /scenarios | Saved scenarios | Explicit scope, assumptions and release reference. |
| GET/POST /documents | List/create knowledge | Scoped permissions/classification. |
| POST /documents/{id}/versions | Add document version | Scan/sanitize; no access before approved. |
| GET /documents/{id}/download | Authorize/download | Current policy and scan state; audit as required. |
| GET /search | Global search | Authorized query results only. |
| GET/PATCH /navigation | Read/manage menu | Each target separately authorized. |
| GET/POST /presentations | List/create presentation | Scoped access. |
| POST /presentations/{id}/publish | Release presentation | Pin authorized releases, validate version. |
| POST /sensitive-access/reveal | Request reveal context | Authorized sensitive read; optional step-up per approved policy; auditable expiry. |
| POST /sensitive-access/hide | End reveal context | Revoke/clear transient context. |
| POST /exports | Create sanitized export | Reauthorize every resource and export capability. |
| POST /imports/validate | Dry run | Scoped upload, schema and conflict checks. |
| POST /imports/commit | Commit approved mapping | Exact validated payload/hash, versions, idempotency. |
| GET /operations/{id} | Resolve unknown operation outcome | Authorized operation owner/scope; safe retry semantics. |
| GET /audit | Filter audit records | Separate audit permission and redaction. |

Sample illustrative payload (synthetic IDs abbreviated for readability; implementation uses actual stable UUIDs):

```json
{
  "title": "Jira Data Center — Access Overview",
  "kind": "custom",
  "workspaceId": "DEMO-APPS",
  "expectedRevision": 4,
  "nodes": [
    {"nodeId":"N1","objectId":"OBJ-NGINX-001","x":100,"y":180},
    {"nodeId":"N2","objectId":"OBJ-JIRA-001","x":400,"y":180}
  ],
  "edges": [
    {"edgeId":"E1","relationshipId":"REL-001","sourceNodeId":"N1","targetNodeId":"N2","style":"glow"}
  ]
}
```

The payload deliberately contains no duplicated object attributes or credentials. A renderer resolves the object and relation records under the requested release and current policy. Draft APIs may accept delta commands or full bounded layout with version checking; choose one documented approach after prototype spike.

## 12. Identity, authorization and sensitive information (release-critical)

### 12.1 Access model (P)

Use role-based action permissions with workspace/resource scope and classification/field conditions. Deny by default. Proposed effective rule: authenticated active identity AND granted action in allowed scope AND resource/field classification clearance AND current lifecycle/version constraints AND any extra action-specific conditions. Explicit deny/mandatory policy restrictions override allow. Ownership is not a bypass. Reuse permission is distinct from view/edit. If a user can edit view A but not canonical shared object B, they may only place B if authorized to reuse it, and cannot edit B through the view. Reused object's original access policy remains effective everywhere. A workspace grant must not automatically propagate to unrelated shared assets. Role inheritance and object-specific overrides remain OQ-04; implement a centralized policy service, not per-screen permission guesses.

Proposed role matrix (scope and sensitivity always apply; `✓` default grant candidate, `—` not implicit):

| Action | Viewer | Presenter | Editor | Reviewer | Catalog admin | Security admin | Auditor |
|---|---|---|---|---|---|---|---|
| Read published permitted content | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ |
| Explore hierarchy/search | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ |
| Run hypothetical simulation | — | ✓ | ✓ | ✓ | — | — | — |
| Create presentations | — | ✓ | ✓ | ✓ | — | — | — |
| Create/edit object drafts | — | — | ✓ | — | — | — | — |
| Create/reuse relations and placements | — | — | ✓ | — | — | — | — |
| Create/edit diagrams | — | — | ✓ | — | — | — | — |
| Submit for review | — | — | ✓ | — | — | — | — |
| Publish approved model | — | — | — | ✓ | — | — | — |
| Manage types/navigation | — | — | — | — | ✓ | — | — |
| Manage grants/classifications | — | — | — | — | — | ✓ | — |
| Read authorized audit | — | — | — | — | — | ✓ | ✓ |
| Reveal restricted fields | Separate grant | Separate grant | Separate grant | Separate grant | Separate grant | Separate grant | Separate grant |
| Export sensitive content | Separate grant | Separate grant | Separate grant | Separate grant | Separate grant | Separate grant | Separate grant |
| Retire shared records | Explicit grant | Explicit grant | Explicit grant | Explicit grant | Explicit grant | Explicit grant | Explicit grant |

Separate grants for reveal, sensitive export (disabled by default) and retirement (impact approval required) are never implicit in a role. The matrix is a proposed baseline, not approved Bank policy. One user may have multiple scoped roles; role combinations do not override explicit deny. Separate administrative duties from content clearance. Publication self-approval policy unresolved (OQ-02); maintain explicit submit/publish actions and test that configured SoD cannot be bypassed via APIs/imports.

### 12.2 Data classification

Proposed labels: Internal, Restricted, Highly Restricted. Confirm terminology against Bank policy. Object, view, relationship, document and individual attribute can be classified. Effective classification cannot be lowered by placing object in a less restricted diagram or assigning a visual alias. Resource-level restrictions govern whether existence itself may be disclosed. Field-level restrictions govern what is shown on otherwise visible resources. Sensitive examples: internal hostnames/IPs, firewall rules, VPN endpoints, network ranges, port topology, privileged procedure details, security-zone layout, credentials reference identifiers. **Actual passwords, private keys, tokens, connection-string secrets and secret values must never be stored in this product.** If secret location needs documentation, use approved non-secret reference identifiers and separate access policy; no retrieval of secret value.

### 12.3 Sensitive-data toggle from screenshot

User-facing control: `Show sensitive details` / `Sensitive details hidden`. Default OFF on sign-in, fresh presentation, new tab/session according to policy. This is a presentation privacy mode in addition to authorization, not a security boundary on its own.

1. With toggle OFF, server sends a safe projection without restricted field values. A permitted object may show a generic label or masked field indicator if existence disclosure is authorized. If the object itself is unauthorized, omit it and any revealing edges/labels/counts. Do not expose hidden fields in HTML, CSS, tooltips, search suggestions, network responses, client state, minimap, print view, exports or screen reader text.
2. User clicks ON. Server verifies explicit reveal grant, current session, resource scope, clearance and configured step-up/expiry policy. If unauthorized, keep OFF and display generic explanation without exposing values. If allowed, return authorized sensitive projection only; not all data globally. Record reveal activation/denial and expiry, resource read/download events as required, never log actual values.
3. While ON, clearly indicate restricted content visible. New resource access rechecks authorization. Navigation/reveal context expiration, logout, role revocation or turning OFF clears transient sensitive data from UI memory, inspector, search snippets, exports cache, tooltips, browser storage and any app-managed client cache. Refetch safe projection. No sensitive data in URL, persistent browser storage, analytics, logs or service worker cache; protected responses use appropriate no-store caching. Do not promise to erase browser screenshots/developer-tool captures already made by authorized users.
4. Presentation starts OFF; allow reveal only if policy explicitly permits, with visible warning. Export is independent: ON does not authorize sensitive export. Copy, download and print operations follow explicit policy. Server must prevent direct API calls bypassing UI. Audit security decisions and ensure revocation works for historical snapshots too.
5. Restricted/omitted topology cannot be inferred from unfiltered global counts, search metadata, graph error details, node positions containing secret values or hidden edges. Redacted placeholders are optional only if existence may be revealed. Where Used and impact reports apply same authorization policy. For documents with mixed content, use separate redacted version or restrict entire document; do not assume regex masking can safely classify arbitrary content.

### 12.4 Security controls

- Authenticate through approved SSO, securely validate issuer/audience/signature/session and active authorization; use approved OIDC flow, CSRF protection for cookie-based sessions, secure cookies, TLS and short-lived credentials. Session/logout/revocation semantics verified with IAM team. Dev auth only isolated synthetic environment, impossible to enable accidentally in production.
- Validate inputs/limits and typed references; parameterized queries; sanitize Markdown/HTML/SVG; safe URL policies; CSP and secure headers; avoid arbitrary code/HTML injection, SSRF, open redirects and path traversal. No arbitrary server requests to a user-entered infrastructure URL in MVP.
- Attachments: approved types, bounded size, quarantine, malware scan, safe preview, least privilege storage, authorized download; no public buckets. Non-executable content disposition where appropriate. Do not serve untrusted HTML in same origin.
- Secrets management: deployment secrets externalized in approved secure store; no hardcoded keys, passwords, tokens, sample production URLs or real bank identifiers in repository, fixtures or logs. Do not upload production maps to Codex/third-party AI. Development uses synthetic data.
- Audit for type/schema changes, object/relation edits, moves, archive/restore, publish/review, permissions, reveal, import/export, protected downloads and security denials per policy. Include immutable event ID, actor subject, scope, target ID, time UTC, outcome, revision, reason, correlation ID, redacted diff/field identifiers. Audit protected from normal editing/deletion. Retention and archival approved separately.
- Rate limits, pagination, request size/depth limits, dependency evaluation bounds, upload scanning limits; prevent malicious graph/import payload resource exhaustion. Access review and security tests for horizontal/vertical privilege escalation, ID enumeration, cache leaks, stale grants and exports.

## 13. Non-functional requirements and operations (P)

Numeric targets below are proposed engineering validation baselines, not Bank SLA commitments. Product owner/IT/security must confirm workload and service expectations (OQ-06). Do not claim performance until measured. Test with synthetic seed plus generated fixtures and document hardware/browser/database versions.

| ID | Quality | Proposed acceptance target / required decision |
|---|---|---|
| NFR-01 | Viewer response | On agreed test environment, p95 authorized 100-node/150-edge view initial interactive render ≤ 3 s; measure browser navigation to usable graph. |
| NFR-02 | Graph responsiveness | 100-node normal view can pan/zoom without sustained visible stutter; target ≥ 30 fps on agreed desktop test device with animation. Test 300 nodes/600 edges as stress case; graceful simplification, no freeze. |
| NFR-03 | Catalog/search | Initial fixture 10,000 objects, 30,000 relations, 500 views, 50 concurrent read users; p95 scoped list/search ≤ 1 s under defined benchmark. Values provisional. |
| NFR-04 | Write integrity | Zero dangling published references, unauthorized mutations or accepted containment cycles in concurrency test suite. |
| NFR-05 | Data durability | Persist accepted saves across reload/restart. Back up DB and attachment store consistently; verify restore including references and audit. RPO/RTO and retention TBD with IT owner before production. |
| NFR-06 | Availability | Internal application service window/SLO TBD; architecture remains usable without optional external status/CMDB services. |
| NFR-07 | Accessibility | Keyboard alternative to drag/drop, visible focus, non-color semantics, reduced motion, readable contrast. Formal accessibility target to be confirmed; automated + manual tests. |
| NFR-08 | Compatibility | Supported managed desktop Chromium browsers initially (Chrome/Edge); version matrix from IT. Viewer adapts to laptop/large display; builder desktop-first. |
| NFR-09 | Security | No unauthorized field exposure in API/UI/search/export/history tests. Human AppSec review and remediation before production; policy and dependency scan results documented. |
| NFR-10 | Privacy | No production Bank data in demo, AI prompts, public services, analytics or external CDN. Application operates on approved internal network without public internet dependency. |
| NFR-11 | Observability | App health endpoint, structured redacted logs, correlation IDs, request/error/latency metrics, job/scan failures. This monitors Explorer itself, not bank infrastructure. |
| NFR-12 | Maintainability | Document module boundaries, API, migrations, setup, rollback/forward compatibility, test execution; no hardcoded maps or policy in component code. |
| NFR-13 | Localization | UI strings externalized; English initial UI proposed; Armenian/Russian language support prepared but translation scope TBD. Unicode object names/docs searchable. |
| NFR-14 | Time | Persist timestamps in UTC; display selected organization/user time zone, proposed Asia/Yerevan; audit shows unambiguous offset. |

Operations: separate dev/test/prod configurations, migration validation before deploy, reproducible image builds, least-privilege DB/file accounts, backup schedule and tested restore runbook, health endpoint for Explorer, logs and troubleshooting guide. Production deployment only after approval. Rollback design must account for schema compatibility; destructive migrations prohibited without backup, test and approved migration plan. Retention, incident ownership, platform RTO/RPO and restore cadence remain TBD. No live scanner, health polling or agent fleet needed in MVP.

## 14. Demonstration dataset and management walkthrough

All data below synthetic and deliberately not an inventory of Bambuchabank. Use logical names and example.internal/test identifiers; no actual internal IPs, credentials, employee details or hostnames. Model logical services as logical, not independent processes unless represented explicitly. Four seed infrastructure systems, shared catalog and optional illustrative network/security views:

| Seed view | Example objects | Detail / scenario |
|---|---|---|
| Jira Data Center | Employees, Nginx, Jira Node 01, Jira Node 02, PostgreSQL, NFS shared home, Monitoring reference, Backup repository; authorized shared identity in separate context view | Node 01 internal: Tomcat, Jira application, Lucene, Marketplace runtime, local home; application child view: workflow, REST/UI, jobs. Fail node vs DB. |
| Digital Banking | Personal mobile, business mobile, API gateway, authentication, application services, core banking, database, integration broker, backup | Gateway internal: TLS listener, token validation, routing, throttling. Reuse shared identity/backup only when modeled as same synthetic instance. |
| Payment Processing | ATM, POS, switch, fraud service, authorization, ledger interface, queue, settlement, backup | Switch internal: message receiver, validation, routing, connector; fail alternate channel. |
| Data Center & DR | Primary site, virtual hosts, VM instances, storage, replication, DR site, backup, recovery services | Hypervisor internal: VM manager, virtual switch, storage adapter; backup flow and modeled recovery. |
| Shared infrastructure | Directory identity, shared backup, example network/VLAN, firewall/VPN, database platform, object storage (S3) | Demonstrate reuse and separate context views. |

Do not seed 1C, Proxmox, S3 or cloud products as actual Bank facts. They may be represented as labeled fictional navigation/example views; actual organization inventory is an onboarding task. V4 is a visual target, exact counts may change to fit normalized object model.

Management demo script:
1. Start Architecture Mode, full portfolio, with logical animation and hidden sensitive details.
2. Search `Jira` using Ctrl+K. Open overview, inspect one node, click Detailed View. Show only internal services, then drill into Jira application and return.
3. Open catalog, expand canonical hierarchy, inspect shared directory identity and Where Used. Show one object ID in two authorized views.
4. Enter builder: create `Demo Integration Architecture`, add existing API gateway and shared identity, create a new logical integration service, define a child service and connect authorized relationships. Arrange, validate, save/publish via demo roles.
5. Show different diagram layouts referencing same object; update draft object description; demonstrate previous publication remains pinned and new release explicitly updates.
6. Run safe redundancy/failure simulation, reset, and explain assumptions. No live status required.
7. Open a runbook and demonstrate search/sensitive-data mode with synthetic fields and two demo users of different clearance.
8. Present new diagram in fullscreen, then export safe image/JSON and verify no sensitive hidden data.

## 15. Acceptance scenarios and traceability

Each test has stable ID; extend test data and automate as code. `Given/When/Then` shorthand below specifies expected observable behavior. Authorization tests must use real backend checks, not mocked button visibility. Record execution evidence and revision. Critical tests block release.

| Test | Given / When / Then | Trace |
|---|---|---|
| AC-001 | Given admin defines a new type with required enum/number; when editor creates instance with invalid value; then API rejects and valid form creates exactly one object. | FR-OBJ-001–003, BG-04 |
| AC-002 | Given two views; when same object reused; then one canonical ID and two placements exist, with independently saved positions. | FR-OBJ-004, BR-003, BG-02 |
| AC-003 | Given existing shared object; when clone; then new ID, allowed attributes copied, no grants/external ID or secret copied. | FR-OBJ-005 |
| AC-004 | Given reused object in two views; when one placement removed; then other placement/object/relation unchanged, local incident edges removed. | BR-003, FR-REL-005 |
| AC-005 | Given Jira Node 01 with children and unrelated peer/database; when Detailed View; then only authorized direct children, no peer or external DB, and Back restores previous view. | E-03, BR-006, BG-03 |
| AC-006 | Given A parent of B; when A moved under B (including concurrent opposite moves); then no cycle accepted and no partial move. | BR-002, FR-OBJ-007 |
| AC-007 | Given child moved to different parent; when draft internal view references old child; then new publish blocked until corrected; prior snapshot retained subject to access. | P-07, BR-004/006 |
| AC-008 | Given editor creates new diagram; when existing and new objects added and connected; then reload retains correct IDs, placements and relation metadata. | FR-VIEW-001–006, BG-04 |
| AC-009 | Given relation with endpoints A/B; when user attaches edge to C or invalid endpoint type; then validation rejects, no dangling relation. | BR-005, FR-REL-001/002 |
| AC-010 | Given communication arrow exists without dependency rule; when endpoint failed in simulation; then no unsupported dependency propagation inferred. | FR-REL-003, FR-SIM-003 |
| AC-011 | Given published v1 and draft v2; when v2 edited; then readers still see v1, release v2 only on atomic publish. | FR-VIEW-007/008, BR-004 |
| AC-012 | Given concurrent editors on same version; when second saves stale revision; then conflict shown and first save preserved. | §9.3, NFR-04 |
| AC-013 | Given publish request commits but response lost; when retry same key; then same outcome returned, no duplicate release/audit business event. | §9.3 |
| AC-014 | Given submitted draft altered after approval; when publish stale approved manifest; then reject or require new review. | §9.1, FR-VIEW-007 |
| AC-015 | Given shared object used by active view; when retire attempted without plan; then blocked with authorized impact list; old release intact. | FR-OBJ-006/008 |
| AC-016 | Given no monitoring configuration; when open any architecture; then full functionality works, no health claim or network probe. | E-01, BR-008, FR-VIS-001 |
| AC-017 | Given Jira two-node quorum; when fail one/both/DB; then calculated result matches §8 rule; reset removes overlay without model writes. | FR-SIM-001–003, BG-05 |
| AC-018 | Given shared canonical ID used across views; when simulate one object failure; then consistent scoped state wherever same release/context resolves it. | §8, FR-SIM-003 |
| AC-019 | Given cyclic communication graph and cyclic hard dependency rules; when validate; then communication cycle allowed, unsupported hard rule cycle rejected. | §8.2 |
| AC-020 | Given required provider unknown and no known quorum; when simulate; then unknown shown, not healthy. | §8.2 |
| AC-021 | Given ordinary viewer and hidden sensitive field; when default render/search/export/inspect network response; then field absent everywhere, no hidden metadata. | FR-SEC-001/002, BG-06 |
| AC-022 | Given viewer lacking reveal grant; when toggle ON or direct reveal API; then denied and hidden state retained. | §12.3 |
| AC-023 | Given authorized reveal active; when toggle OFF/logout/expiry; then subsequent projection safe, client transient state cleared; no persistent sensitive cache. | §12.3 |
| AC-024 | Given user can view diagram but cannot see shared object; when view/render/where-used/simulation accessed; then no unauthorized object/edge/metadata or counts disclosed. | BR-007, §12 |
| AC-025 | Given editor permitted view edits but not object edits; when update shared object through API or embedded inspector; then denied; layout edit allowed. | §12.1 |
| AC-026 | Given historical release once accessible; when clearance revoked; then history/render/export access denied or redacted under current policy. | BR-004 |
| AC-027 | Given sensitive reveal ON but export grant absent; when export requested; then sanitized export or denial per policy; never restricted values. | FR-PRES-003, §12.3 |
| AC-028 | Given restricted document or quarantined attachment; when direct download/search requested; then denied or omitted; approved file remains authorized. | FR-DOC-003, FR-KNW-002 |
| AC-029 | Given malicious HTML/SVG/URL in object/doc/import; when saved/rendered; then sanitized/rejected; no script execution or server-side network fetch. | §12.4 |
| AC-030 | Given JSON export of synthetic full authorized model; when dry-run/import into empty demo scope; then canonical identity mapping, hierarchy, edges and placements preserved. | FR-IMP-001 |
| AC-031 | Given duplicate import request or conflicting UUID; when retry/commit; then idempotent result or explicit conflict, no partial duplicate objects. | §10, §9.3 |
| AC-032 | Given administrator configures menu target; when authorized/unauthorized users navigate via menu and direct URL; then allowed route works, protected target not disclosed. | FR-NAV-001/003 |
| AC-033 | Given authorized document/object; when Ctrl+K search; then matching result opens correct revision; restricted result absent. | FR-NAV-004, BG-01 |
| AC-034 | Given presentation with pinned releases; when live working objects change; then sequence still uses pinned release/current authorization and starts with sensitive mode OFF. | FR-PRES-001/002 |
| AC-035 | Given reduced-motion preference; when graph opens; then static direction/category remains understandable, animation disabled; keyboard add/connect works. | FR-VIS-004, NFR-07 |
| AC-036 | Given object update/move/publish/reveal/export; when auditor queries; then audit records outcome, revisions/actor/time without secret values. | FR-SEC-003, BG-07 |
| AC-037 | Given approved backup of application DB/files; when restored to isolated test environment; then records, manifests, attachments and audit integrity verified. | NFR-05 |
| AC-038 | Given representative synthetic graph and workload; when benchmark run; then measured NFR-01–03 results documented, failures not marked pass. | NFR-01–03 |
| AC-039 | Given direct unauthenticated/cross-scope API calls and tampered IDs; when attempted; then no protected data or mutation; safe correlation errors. | NFR-09, FR-SEC-001 |
| AC-040 | Given model has missing review date/unknown facts; when portfolio opened; then completeness/review issue shown, not a fabricated service status. | FR-ADM-002, E-01 |

Testing layers: domain unit tests (hierarchy, relation/rule validation, simulation, classification); database integration tests (FKs, transactions, versions, concurrency, migrations); API contract/auth tests (positive/negative and direct URLs); end-to-end browser tests (builder, reuse, drill, search, publication, presentation); security tests (restricted projections, SSRF/XSS, malicious import, role revocation, file safety); load/render tests; backup/restore smoke test. Use test-specific synthetic identities and data. Human review of architecture/security before release. Never report tests as passed unless executed and evidence retained.

## 16. Delivery plan for Codex

Implement vertical slices with migrations, tests, UI, API and documentation together. Phase IDs are order/dependencies, not duration estimates. No external monitoring until MVP acceptance. Each phase produces reviewable working code. Start with M0 and M1; resolve schema/security blockers before M2. Keep reference prototype intact for visual comparison.

| Milestone | Scope and dependency | Exit gate |
|---|---|---|
| M0 — Foundation & decisions | Establish repo, AGENTS.md, requirements, decision log, stack/version/license review, local synthetic environment, CI checks, UX reference/spike. | Reproducible build; agreed blocking decisions recorded or reversible foundation only. |
| M1 — Viewer & sample data | Reusable graph components, visual tokens, four synthetic maps, zoom/pan/filters, separate object detail, default architecture mode. | V4-style viewer; no default health claims; AC-005/016/035 baseline. |
| M2 — Persistence, identity & policy | PostgreSQL schema/migrations, workspaces, scoped authorization, SSO integration or approved test auth, canonical object/type/relationship/hierarchy, sensitivity projection. | AC-001–007, 021–026, 039 for implemented routes; no unsecured admin endpoints. |
| M3 — Object catalog & builder | Type designer, object editor, hierarchy move, reuse/clone, where-used, visual create/connect/layout and draft save. | AC-002–009, 012, 025; create new diagram end-to-end. |
| M4 — Lifecycle & publication | Draft/review/release manifests, diff/impact, version history, retirement, restoration, audit. | AC-011–015, 026, 036; consistent release and concurrency tests. |
| M5 — Knowledge & navigation | Configurable menu, global search, documentation, files, risk/recovery notes, owner/review metadata. | AC-028/029/032/033/040; permission-safe search/docs. |
| M6 — Simulation & presentations | Rule designer, isolated deterministic scenario engine, cross-view canonical impact, presentation builder, motion/presentation controls. | AC-010/016–020/034/035; management walkthrough. |
| M7 — Exchange & hardening | JSON dry-run/import, safe export, performance benchmarks, restore, threat review, operations, UAT. | AC-027/030/031/037/038 and all applicable tests; human go/no-go. |
| M8 — Optional extensions (F) | Read-only Jira Assets mapping, optional health status adapters, deeper templates, collaboration, AI assistance if approved. | Independent requirements/security review; not required to ship MVP. |

### 16.1 Repository structure (proposed)

```text
infrastructure-explorer/
  AGENTS.md
  README.md
  docs/
    TECHNICAL_REQUIREMENTS.md
    DECISIONS.md
    IMPLEMENTATION_STATUS.md
    API.md
    SECURITY.md
    TEST_PLAN.md
    RUNBOOK.md
  reference/
    Infrastructure_Explorer_Concept_v4.html
  frontend/
  backend/
    Domain/
    Application/
    Infrastructure/
    Api/
  tests/
    unit/
    integration/
    e2e/
    security/
    performance/
  seed/
  deploy/
  docker-compose.yml
  .env.example
```

Names may follow approved framework conventions. No dependency on externally hosted UI assets. Maintain requirements traceability in implementation status. Every milestone: read AGENTS.md and relevant FR/AC; inspect existing code; propose limited plan; implement; run tests/build/migrations; report changed files, evidence, unresolved risks and next milestone. Do not implement entire project in one unreviewed change. Do not mark placeholder/stub functionality as complete. Do not use real production credentials or network. No production deployment by Codex without explicit authorization and approved human change process.

## 17. Decision register and open questions

The draft intentionally supplies a coherent proposed baseline to enable development preparation, while leaving material policy decisions open. Suggested decision owners are roles, not assigned named people.

| ID | Decision / question | Recommended baseline | Required before / suggested owner | State |
|---|---|---|---|---|
| DEC-01 | Product primary purpose | Architecture/knowledge/presentation, optional health | Product owner | Established E-01 |
| DEC-02 | Object model | Create/reuse/hierarchy; selected-object-only separate detail | Product owner | Established E-03/04; specific semantics proposed |
| DEC-03 | Visual style | V4 neon logical flows and screenshot-inspired configurable navigation | Product owner | Established direction, detailed design proposed |
| OQ-01 | Organization and data boundaries: single bank workspace model vs group-company/tenant isolation? | Single internal organization + scoped workspaces; do not assume cross-company access. | Before persistent schema/authorization; product/security | Open |
| OQ-02 | Publication policy: direct publication vs mandatory reviewer, self-approval restrictions, pinned vs latest views | Draft/review support; pinned releases; configurable direct/reviewer policy with exact-version approval. | Before lifecycle implementation; architecture governance | Open |
| OQ-03 | Approved tech stack/deployment, package versions, CI, storage and network zone | React/TS + .NET + PostgreSQL + approved SSO; modular monolith. | Before M2; IT architecture/DevOps | Open |
| OQ-04 | Access scope and inheritance: role grants, per-object override, explicit deny, admin access | Scoped grants + clearance, deny by default; one canonical parent not automatic grant. | Before protected data model; IAM/security | Open |
| OQ-05 | Sensitivity labels, existence masking, reveal step-up/expiry, exports, simulation over hidden graph | Server-side projection; OFF default; no secrets, no sensitive export by default; incomplete impact if visibility insufficient. | Before sensitive implementation; information security | Open |
| OQ-06 | Expected scale, concurrency, latency, service window, retention, application backup/DR and storage quotas | §13 provisional benchmarks; validate with actual approved workload and policy. | Before production sizing/UAT; IT/product | Open |
| OQ-07 | Canonical source of truth and Jira Assets relationship | Manual catalog initially; future explicit ownership/mapping; no bidirectional sync until decided. | Before integration; CMDB owner | Open |
| OQ-08 | Object hierarchy constraints: one canonical parent vs multiple ownership parents; nested detail and grouping rules | One canonical parent, arbitrary permitted nesting, external reuse via references/views; prevent cycles. | Before schema commitment; architecture owner | Open |
| OQ-09 | MVP publication granularity: object revisions separately published or released with a view; review policy for types | Atomic coherent release manifest for linked drafts, support independent object release with no silent published-view update. | Before M4; architecture owner | Open |
| OQ-10 | Documentation/storage: inline articles, allowed file types, max sizes, scanner, protected attachments, retention | Sanitized Markdown and authorized versioned files with quarantine; no arbitrary external fetch. | Before M5; security/operations | Open |
| OQ-11 | Languages, presentation export formats and branding | English initial; prepare i18n; PNG/SVG and authorized JSON proposed. | Before UX acceptance; product | Open |
| OQ-12 | Simulation depth, hard cycles, cross-level behavior and owner of validated dependency rules | Explicit AND/OR/quorum, deterministic acyclic hard rules, logical assumptions; no actual action. | Before M6; architecture owner | Open |
| OQ-13 | Need for optional live status at all, approved data sources | Defer; disabled by default, no monitoring prerequisite. | Future roadmap; product/operations | Open |
| OQ-14 | Deletion, access revocation, audit retention, offboarding and historical redaction | Soft retirement, no normal hard delete, current permissions on history; follow approved policy. | Before production; security/records owner | Open |
| OQ-15 | Documentation quality governance: ownership assignment, review frequency, approval responsibility | Named accountable role/team and review dates; configurable policy, no fabricated dates. | Before onboarding actual inventory; product/architecture | Open |

**First decision to confirm:** OQ-01 and OQ-08 affect the core schema and authorization model. Proposed default is one organization with scoped workspaces, one canonical containment parent per object, reusable references across authorized views. Confirm whether cross-legal-entity separation or multiple ownership parents are mandatory before irreversible schema work. Remaining questions need not block synthetic UI demonstration.

## 18. Risk register and production readiness

| Risk | Consequence | Mitigation / release gate | Owner (proposed) |
|---|---|---|---|
| R-01: Diagram copies become independent facts | Contradictory infrastructure documentation | Canonical IDs, reference placements, Where Used, duplicate review, immutable revisions. | Architecture |
| R-02: Hidden toggle implemented only in frontend | Confidential topology leaks through API/export/cache | Server projection, classification, deny-by-default, direct API tests, security review. | Security |
| R-03: Animated flows look like telemetry | Management misinterprets diagrams as real operational state | Default Architecture Mode and persistent logical-flow legend; separate simulation/live modes. | Product |
| R-04: Incorrect dependency rules | Misleading disaster impact | Explicit rules, assumptions, owner review, unknown states; no automated remediation. | Architecture |
| R-05: Published views change unexpectedly | Historical presentations become unreliable | Release pins, impact/rebase workflow, current permission checks. | Governance |
| R-06: Shared reference becomes cross-scope access bypass | Confidential asset exposure | Authorize target object independently in every read/reuse/render, including history/search. | Security |
| R-07: Stale model | Outdated architecture decisions | Owner, provenance, review dates, review queue and periodic review process. | Object owners |
| R-08: Oversized maps degrade UX | Presentation unusable | Group/filter/drill-down, animation culling, benchmark, limits based on test evidence. | Engineering |
| R-09: Prototype reused as production | Hardcoded data and absent security/persistence | Reference only; normalized backend and tests; production readiness review. | Engineering |
| R-10: AI development exposes internal facts | Confidential information leaves organization | Synthetic data only, no credentials, approved tooling and human review. | Security / development |
| R-11: Import/revision concurrency corrupts graph | Broken references and history | Transactions, constraints, version tokens, idempotency, dry-run, concurrency tests. | Engineering |
| R-12: Scope creep into monitoring/CMDB | Cost and complexity without business value | Explicit out-of-scope list and independent future adapters. | Product |
| R-13: Unreviewed package/license/deployment choice | Operational, legal or supply-chain issues | Approved supported versions, license review, dependency scans, reproducible builds. | Engineering / IT |

Production readiness requires approved decisions affecting security/data boundaries, current deployment/retention policy, executed acceptance tests, app security review, verified backup/restore, operational ownership, documentation and management UAT. This specification is not evidence of implementation, performance, compliance or production authorization. Mark unresolved items as open; do not invent completed work or test outcomes.

## 19. Glossary

| Term | Meaning |
|---|---|
| CMDB | Configuration Management Database; potential external authoritative catalog for specific fields. |
| Canonical object | Single infrastructure identity reused by reference. |
| Containment | Parent-child structure of internal objects; distinct from dependency and menu grouping. |
| View / placement | Visual projection / occurrence of canonical object in a diagram. |
| Release | Immutable version manifest for coherent published content. |
| SSO / OIDC | Single sign-on / OpenID Connect. |
| RBAC / ABAC | Role-based / attribute-based access control. |
| RPO / RTO | Recovery point / recovery time objective; actual values require approval. |
| S3 | Object-storage API/protocol family; vendor choice not established. |
| DR | Disaster recovery. |
| Logical flow | Modeled data/communication direction, not measured traffic. |
| Scenario | Hypothetical failure set and assumptions evaluated against a versioned model. |
| UAT | User acceptance testing. |
| SoD | Segregation of duties. |

End of specification.
