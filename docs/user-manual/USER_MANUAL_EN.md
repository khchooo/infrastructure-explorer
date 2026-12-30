# Infrastructure Explorer — Complete User Manual (English)

> **Language:** English | [Հայերեն տարբերակ (Armenian Manual)](./USER_MANUAL_HY.md)  
> **Scope:** Full platform user guide covering every screen, workflow, and business rule across **Overview**, **Architecture**, **Design**, **Governance**, **Presentations**, and **Administration**.  
> **Dataset Notice:** All screenshots and examples in this manual use **100% synthetic `Bambuchabank`** data (including the synthetic **Jira Data Center** and **Enterprise AI Agent** reference architectures). No real bank systems, IP addresses, or credentials are represented.

---

## Table of Contents

1. [What Is Infrastructure Explorer & Core Logic Rules](#1-what-is-infrastructure-explorer--core-logic-rules)
2. [Workspace Shell, Global Search, Themes & Languages](#2-workspace-shell-global-search-themes--languages)
3. [Architecture Exploration (Read-Only Views)](#3-architecture-exploration-read-only-views)
   - [3.1 Overview (`/`)](#31-overview-)
   - [3.2 Enterprise Architecture (`/architecture`)](#32-enterprise-architecture-architecture)
   - [3.3 Published Architecture View (`/diagram`)](#33-published-architecture-view-diagram)
   - [3.4 Enterprise Map (`/enterprise-map`)](#34-enterprise-map-enterprise-map)
   - [3.5 Dependency Explorer (`/dependency-explorer`)](#35-dependency-explorer-dependency-explorer)
   - [3.6 Browse Infrastructure (`/browse`)](#36-browse-infrastructure-browse)
   - [3.7 Scoped Object Detail & API Catalog (`/object-detail`)](#37-scoped-object-detail--api-catalog-object-detail)
4. [Design & Modeling (Authoring Views)](#4-design--modeling-authoring-views)
   - [4.1 Architecture Builder (`/builder`)](#41-architecture-builder-builder)
   - [4.2 Object Library (`/catalog`)](#42-object-library-catalog)
   - [4.3 More Design Tools (`/design-tools`)](#43-more-design-tools-design-tools)
5. [Governance, Integrations & Failure Simulation](#5-governance-integrations--failure-simulation)
   - [5.1 Technical Debt & Jira Assets (`/tech-debt`)](#51-technical-debt--jira-assets-tech-debt)
   - [5.2 Live Status & Checks (`/live-status`)](#52-live-status--checks-live-status)
   - [5.3 Disaster Simulator (`/simulator`)](#53-disaster-simulator-simulator)
6. [Executive Presentations (`/presentations`)](#6-executive-presentations-presentations)
7. [Administration, Security & Audit](#7-administration-security--audit)
   - [7.1 System Settings (`/admin-settings`)](#71-system-settings-admin-settings)
   - [7.2 Audit Log (`/admin-audit`)](#72-audit-log-admin-audit)
8. [Scheduled Roadmap Capabilities (`/roadmap`)](#8-scheduled-roadmap-capabilities-roadmap)
9. [Keyboard Shortcuts & Role Matrix](#9-keyboard-shortcuts--role-matrix)

---

## 1. What Is Infrastructure Explorer & Core Logic Rules

**Infrastructure Explorer** is an internal bank **infrastructure catalog, architecture knowledge platform, and interactive architecture map** built for IT Operations, architects, application owners, security reviewers, auditors, and executive leadership.

It is an **architecture modeling and presentation platform**—**not** a network scanner, active monitoring tool, device controller, or remediation engine.

### 1.1 Four Strictly Separated Data Sources & Modes

To prevent confusion between design facts, inventory records, monitoring telemetry, and hypothetical analysis, the platform enforces strict separation across four layers:

| Layer / Mode | Purpose | Default State | Can It Overwrite Canonical Architecture? |
| --- | --- | --- | --- |
| **1. Architecture Mode** | Authoritative canonical objects, containment hierarchy, typed relationships, and immutable published diagrams. Animated particles show **logical relationships**, never real-time network traffic. | **ON by default** | Authoritative source (via audited Editor/Admin writes & published releases) |
| **2. External Inventory & Technical Debt (Jira Read-Only)** | Read-only Jira Assets mappings and Jira technical debt issue links. | Separate register + **Debt overlay OFF by default** | **No.** Conflicts are flagged explicitly while Explorer facts stay intact. |
| **3. Live Status (Monitoring API Adapter)** | Opt-in read-only status overlay normalized from a central monitoring API with explicit timestamps and freshness TTLs. | **OFF by default** | **No.** Uses `Operational`, `Degraded`, `Unavailable`, `Maintenance`, `Unknown` (stale/outage), and `Unmonitored` (unmapped). **Never defaults to "Healthy".** |
| **4. Isolated Failure Simulation** | Deterministic "what-if" failover modeling evaluated strictly over explicit `DependencyRule` quorum definitions. | Separate studio (`/simulator`) | **No.** Zero network calls, zero canonical DB mutations. |

### 1.2 Core Graph & Identity Invariants

Understanding five foundational rules explains how every screen behaves:

1. **One Canonical Identity, Many Diagram Placements:** Every infrastructure component (e.g., `SVC-AUTH-TOKEN` — *Identity Token Service*) has **one** immutable canonical UUID in the catalog. Placing it on five different diagrams creates five independent **placements** (with separate `X/Y` coordinates), not five copies.
2. **Reuse ≠ Clone, and Remove Placement ≠ Delete Object:**
   - **Reuse** places a reference to the existing canonical object on a diagram.
   - **Clone** creates a brand-new canonical object with a new UUID, copying only explicitly cloneable attributes—never reuse grants, external IDs, or sensitive fields.
   - **Removing a placement** from a diagram leaves the canonical object and all other diagrams intact.
3. **Containment vs. Typed Relationships vs. Presentation Zones:**
   - **Containment (`parentObjectId`)** defines what lives *inside* an object (single parent, cycle-free—e.g., `Jira Node 01 → Jira Application Core → Workflow Engine`).
   - **Typed Relationships** define directional logical interactions (`Calls API`, `Reads / Writes`, `Authenticates Via`, etc.) validated against allowed source/target object types.
   - **Presentation Zones** (dashed containers on a diagram such as `EDGE INGRESS` or `APPLICATION CLUSTER`) are purely visual grouping boxes and do **not** alter canonical hierarchy.
4. **Draft Isolation & Immutable Published Releases:** Working drafts are private to authorized workspace editors. Cross-diagram views (**Enterprise Map**, **Dependency Explorer**, **Published Architecture View**) read **only published immutable releases**. Editing a draft never changes what readers see until a new release is explicitly published.
5. **Server-Side Security & Default-OFF Sensitive Data:** Every screen enforces workspace role (`Viewer`, `Editor`, `Admin`, `Auditor`), 3-tier classification (`Internal`, `Restricted`, `HighlyRestricted`), and explicit cross-workspace reuse grants **on the server**. Unauthorized objects, relationships, counts, and paths are omitted completely before data reaches the browser. Sensitive fields are **OFF by default** and never sent in hidden payloads.

---

## 2. Workspace Shell, Global Search, Themes & Languages

Every page shares a consistent **ASH Corporate Design System** layout:

- **Left Sidebar (Collapsible `248 px`):** Organized into logical groups—**Overview**, **Architecture**, **Design**, **Governance**, **Knowledge**, and **Administration**. Click the menu button (`☰`) in the top-left to collapse or expand the sidebar for maximum canvas space.
- **Top Bar:**
  - **`Search Ctrl K`:** Opens the **Global Search** modal from any screen.
  - **`EN | ՀՅ | РУ`:** Switches the entire interface live between **English**, **Armenian**, and **Russian** without losing your place.
  - **Theme Toggle (`☾` / `☀`):** Switches between **ASH Corporate Light** (default) and **ASH Dark** themes.
  - **Identity Switcher *(Development/Demo Environments Only)*:** Allows testing different roles (`Maya Petrosyan` Core Editor, `Armen Hakobyan` Payments Editor, `Ani Sargsyan` Core Viewer, `David Martirosyan` Security Admin, `Lilit Grigoryan` Security Auditor). In production, this is replaced by corporate OIDC SSO.
  - **`Present`:** Collapses navigation chrome for distraction-free screen sharing; press `Escape` to exit without losing state.

### Global Search (`Ctrl+K` / `Cmd+K`)

![Global Search modal showing authorized objects, diagrams, and API contracts](./images/en/02_global_search.png)

**How to use it:**
1. Press `Ctrl+K` (or `Cmd+K` on macOS) or click **Search** in the top bar.
2. Type any keyword, canonical key (e.g., `APP-AI-AGENT`), diagram code (`DIA-JIRA-DC-01`), or API key (`API-OIDC-TOKEN`).
3. Results are grouped server-side into **Objects & services**, **Diagrams**, and **API contracts**, respecting your exact permissions.
4. Click any result to navigate directly to its Published Architecture View or Scoped Object Detail.

---

## 3. Architecture Exploration (Read-Only Views)

### 3.1 Overview (`/`)

![Overview portfolio page with KPI cards and 7 architecture domains](./images/en/01_overview.png)

**Purpose:** Landing dashboard providing an instant authorized summary of the enterprise architecture portfolio.

**Logic & Features:**
- **KPI Cards:** Live server-calculated counts for **Published diagrams**, **Canonical objects**, **API contracts**, and **Ownership teams**. Counts strictly exclude unauthorized workspaces, hidden classification tiers, and unpublished drafts.
- **Architecture Domains Grid:** Displays every published domain card (e.g., *Core Ledger Data Architecture*, *Data Center and Disaster Recovery*, *Digital Channels*, *Enterprise AI Agent*, *Enterprise Identity & Access*, *Jira Data Center*, *Payments Switching*) with:
  - Latest published version badge (`Release 2`)
  - Mini topology preview strip showing core components
  - Authorized object, relationship, zone counts, and defined `RTO` (only shown when real metadata exists)
  - **Open topology** button → opens the clean read-only **Published Architecture View (`/diagram`)**
  - **Edit diagram** button *(visible only to authorized Editors/Admins)* → opens that exact diagram's editable draft directly in **Architecture Builder (`/builder`)**

---

### 3.2 Enterprise Architecture (`/architecture`)

![Enterprise Architecture domain directory](./images/en/03_enterprise_architecture.png)

**Purpose:** Full directory of all published architecture domains with quick search and filtering.

**How to use it:**
- Browse all authorized domains in one searchable catalog.
- Click **Open topology** to inspect a domain's published release, or **Edit diagram** (if authorized) to begin a draft update.

---

### 3.3 Published Architecture View (`/diagram`)

![Published Architecture View of Jira Data Center with flow chips, minimap, and Object Details drawer](./images/en/04_published_diagram.png)

**Purpose:** The primary read-only canvas for exploring published infrastructure diagrams cleanly without form clutter.

**Key Controls & Logic:**
1. **Header Metadata:** Shows workspace key, release badge (`Published · v2`), authorized object/relationship counts, defined `RTO`, and a **Release history dropdown** to inspect immutable historical releases (current authorization is always re-applied even on historical releases).
2. **Operating Mode Switch:**
   - **Architecture *(Default)*:** Logical architecture view with zero operational health assumptions.
   - **Simulation (M9):** Links to **Disaster Simulator (`/simulator`)** pre-scoped to this diagram.
   - **Live Status *(Opt-In)*:** Enables the read-only central monitoring adapter overlay (see [Section 5.2](#52-live-status--checks-live-status)).
3. **Debt Overlay Button *(Opt-In, OFF by default)*:** Overlays authorized read-only Jira Technical Debt severity/count pills on nodes without modifying Architecture Mode.
4. **Intelligent Traffic-Flow Filtering:**
   - Click any flow category chip (e.g., `Network / access`, `Data / database`, `Storage / file`, `Identity / security`, `Backup / recovery`, `Monitoring / optional`).
   - Matching connections remain bright and animated; unrelated connections **dim smoothly** while keeping the full layout and contextual nodes intact.
   - Click the active category again or click **Show all** to restore every flow.
5. **Flow Animation (`Flow on` / `Flow off`):**
   - Animated SVG particles travel in the true source → target direction along orthogonal paths to visualize logical flow direction.
   - Automatically honors OS `prefers-reduced-motion` and simplifies particle rendering on exceptionally dense graphs (`>150` edges) to preserve responsiveness.
6. **Find on Diagram, Zoom & Minimap:**
   - Type in **Find on diagram** to highlight and center matching objects (`Enter` / step button cycles through multiple matches).
   - Use `-`, `+`, **Fit**, mouse wheel/pan, or drag directly inside the **category-colored Minimap** in the bottom-right corner.
7. **Slide-Over `Object Details` Drawer:**
   - Closed by default so the diagram fills the full width.
   - Click any object card to open the right-side inspector without resetting your zoom or viewport.
   - Displays **Overview & metadata** (owner, classification, workspace, canonical UUID), **Parent hierarchy**, **Internal Services**, **Dependencies & relationships**, **Where Used** across published diagrams, **Provided & Consumed APIs**, and read-only **Technical Debt** / **Jira Assets** / **Live Status** accordions.
   - Quick actions: **Detailed View** (drills into internal services while saving exact return viewport state), **Explore dependencies**, and **Edit object** (if authorized).

---

### 3.4 Enterprise Map (`/enterprise-map`)

![Enterprise Map showing Domain & Shared Objects bipartite graph](./images/en/05_enterprise_map.png)

**Purpose:** Reveals how shared canonical infrastructure objects connect multiple published architecture domains across the bank.

**Two Interactive Tabs:**
1. **Domain & Shared Objects *(Default)*:**
   - Shows three authorized KPIs: **Published diagrams**, **Canonical objects**, and **Shared objects** (canonical objects reused across `≥ 2` published diagrams).
   - Left column lists every published **Architecture Domain**; right column lists every **Shared Object** (e.g., `SVC-AUTH-TOKEN`, `DB-BACKUP-VAULT`, `SVC-TELEMETRY-HUB`).
   - **Important visual logic:** Connecting lines are **undirected dashed membership curves**—visually distinct from directed infrastructure relationship arrows.
   - Click any **Domain** card to highlight all shared objects inside it and open a quick action panel; click any **Shared Object** card (e.g., *Identity Token Service*) to highlight every domain that depends on it, jump to **Dependency Explorer**, or open any source diagram directly.
   - Below the board, the **Shared Canonical Objects** inventory table lists owners, domains, and one-click dependency exploration.
2. **Unified Topology:** Displays the unified cross-diagram published graph spanning all authorized published releases with category/workspace filters and `Ctrl+K` search.

---

### 3.5 Dependency Explorer (`/dependency-explorer`)

![Dependency Explorer focused on SVC-AUTH-TOKEN with upstream/downstream graph](./images/en/06_dependency_explorer.png)

**Purpose:** Focus-driven impact and provenance analysis centered on a single canonical object across all published diagrams.

**How to use it:**
1. Select or search any published **Focus object** (e.g., `SVC-AUTH-TOKEN`).
2. Choose **Direction:**
   - **Both** — shows callers and dependencies together
   - **Upstream (Dependents)** — who depends on this object
   - **Downstream (Dependencies)** — what this object depends on
3. Set **Depth (`1`–`4` hops)** and optional **Relationship type** filter. Traversal is server-bounded and cycle-safe (cyclic communication graphs never cause infinite loops).
4. Click any visible node and use **Expand upstream**, **Expand downstream**, or **Collapse branch** to grow/prune branches incrementally.
5. **Relationships & Published Sources Table:** Every edge shows its **Source diagram** and exact **Published release** (relationship provenance). Clicking a provenance link opens that exact immutable release in `/diagram` with the relationship highlighted, and clicking **Back** restores your exact Dependency Explorer focus, filters, and viewport.

---

### 3.6 Browse Infrastructure (`/browse`)

![Browse Infrastructure 12-category tile grid and filtered catalog table](./images/en/07_browse_infrastructure.png)

**Purpose:** Fast inventory browsing organized into **12 banking infrastructure categories**:
*Business applications, Network & VLANs, Data centers, Virtualization, Servers, Databases, Storage, Integrations & APIs, Security & firewalls, Identity & access, Cloud infrastructure, and Backup & DR.*

**Logic:**
- Each tile displays the exact count of authorized canonical objects in that category (never inflated by hidden objects).
- Click any tile to filter the inventory table below; click **All categories** to reset.
- Click **Open details** or **Explore dependencies** on any row to inspect the object deeply.

---

### 3.7 Scoped Object Detail & API Catalog (`/object-detail`)

![Scoped Object Detail for Enterprise AI Agent Gateway showing 6 direct internal children](./images/en/08_scoped_object_detail.png)

**Purpose:** Multilevel internal drill-down into a single canonical object with strict separation between internal components, external dependencies, and API contracts.

**Critical Scoping Logic (`AC-005`):**
- **Tab 1 — Internal Services:** Shows **only the authorized direct containment children** of the selected object and the relationships between those children. Unrelated peers, grandchildren, and external databases are **never** mixed into the internal canvas.
  - *Example 1 (Enterprise AI Agent — 3 levels):* `Enterprise AI Agent Gateway` → `Synthetic Model Gateway` → `GPU Server A` → `L40S GPU / CPU-RAM / NVMe / NIC Hardware`.
  - *Example 2 (Jira Data Center — 4 levels):* `Jira Data Center` → `Jira Node 01` → `Jira Application Core` → `Workflow Engine` → `Transitions / Post-Functions`.
  - Select any child with sub-services and click **Detailed View** to drill down recursively. Breadcrumbs track your exact hierarchy path, and **Back to parent** restores your originating diagram, release, selection, zoom/pan viewport, flow filter, and inspector state after server re-authorization.
- **Tab 2 — External Dependencies:** Lists **External Upstream Callers** and **External Downstream Dependencies** separately from internal services, with direct links into Dependency Explorer.
- **Tab 3 — APIs Provided & Consumed:**
  - Displays all authorized **Provided APIs** and **Consumed APIs** (protocol, contract version, logical endpoint pattern, auth scheme, owner team, classification, and authorized consumer list—unauthorized consumers are omitted server-side).
  - Authorized Editors/Admins can **Register API contract** and **Link consumer object** directly from this tab.

---

## 4. Design & Modeling (Authoring Views)

### 4.1 Architecture Builder (`/builder`)

![Architecture Builder showing Jira Data Center draft workspace](./images/en/09_architecture_builder.png)

**Purpose:** Visual drag-and-drop workspace for creating, editing, saving, reviewing, and publishing architecture diagrams.

**Step-by-Step Authoring Workflow:**
1. **Select or Create a Diagram:**
   - Pick an existing diagram from the **Diagram** dropdown (or click **Edit diagram** from any Published Architecture View to jump straight into its draft), or click **`+ New diagram`**.
   - Choose a **Publication policy:**
     - **Direct publish** — an Editor/Admin can publish directly once saved.
     - **Four-eyes approval** — requires a second authorized reviewer to approve (`Draft → Submit for review → Approve draft → Publish release`). If any underlying canonical object changes after submission/approval, the server rejects stale approvals/publishes (`409 Conflict`) and resets the draft for clean re-submission.
2. **Add Objects to the Canvas:**
   - **Reuse objects from the library:** Open the horizontal **Reuse objects from the library** strip, search authorized objects, and **click** or **drag-and-drop** them onto the canvas.
   - **`+ Create canonical object`:** Creates a brand-new canonical object in the catalog and immediately places it on your diagram.
3. **Connect Placements:**
   - **Option A (Canvas Drag):** Drag from a node's side handle dot (`●`) to another node's handle dot—the **Connect placements** dialog opens pre-filled.
   - **Option B (`Connection form` button):** Click **Connection form** in the toolbar, choose **Source placement**, **Target placement**, **Relationship type** (e.g., `Calls API`, `Reads / Writes`, `Authenticates Via`), **Logical flow style** (`Solid`, `Dashed`, `Animated`), and **Protocol** (e.g., `HTTPS`), then click **Connect placements**.
   - *Validation rule:* The server enforces allowed source/target object types (for example, `Reads / Writes` requires a `Database` target) and cross-workspace reuse grants. Any validation message appears clearly inside the dialog.
4. **Organize Layout:**
   - **`+ Add zone`:** Adds a dashed visual presentation container (does not change canonical parent hierarchy).
   - **Drag nodes/zones:** Snaps cleanly to a `20 px` grid. One completed drag = one **Undo** (`↶`) / **Redo** (`↷`) step.
   - **`Auto layout`:** Runs zone-respecting ELK auto-arrangement cleanly without overlapping labels. Manual coordinates are preserved unless you explicitly click **Auto layout**.
5. **Preview, Save Draft & Publish:**
   - Toggle **Preview** to inspect the draft without editing handles.
   - Click **Save draft** (protected by optimistic concurrency—if another editor saved a newer version, HTTP `409 Conflict` prevents silent overwrites).
   - Click **Publish release** (or **Submit for review** → **Approve** → **Publish** for four-eyes diagrams). Publishing creates an **immutable release snapshot** with idempotency protection and updates the Enterprise Map & Dependency Explorer atomically.
   - Use **Previous versions** to inspect any immutable historical release.

---

### 4.2 Object Library (`/catalog`)

![Object Library showing canonical object list and detailed management panel](./images/en/10_object_library.png)

**Purpose:** Full master register for managing canonical infrastructure objects, containment hierarchy, relationships, cloning, and cross-workspace reuse grants.

**Key Capabilities & Logic:**
- **Search & Filters:** Search by key, title, team, or type; filter by **Workspace** and **Object type**.
- **Sensitive Details Toggle (`Sensitive details: Hidden (OFF)`):** Strictly **OFF by default**. When toggled ON by an authorized user with sufficient clearance, the server audits the reveal event and returns authorized restricted fields; viewers without permission receive HTTP `403` and the toggle reverts safely to OFF.
- **`+ New Object`:** Creates a new canonical object with validated type schema attributes, home workspace, optional canonical parent, classification, and owner team.
- **`+ New Relationship`:** Registers a typed directional relationship between two authorized objects.
- **Clone Object (inside right-hand panel):** Creates a new canonical object with a **new UUID** and copies only attributes marked cloneable in the object type schema. **Never** copies reuse grants, external asset IDs, or sensitive values.
- **Move Canonical Parent:** Re-parents an object under another active object in the same workspace. Both the API transaction and a PostgreSQL trigger block any hierarchy cycle.
- **Cross-Workspace Reuse Grants:** Authorized Admins/owners can explicitly grant another workspace read/reuse access to a canonical object (e.g., granting `WS-BAMBUCHA-PAYMENTS` reuse of `SVC-AUTH-TOKEN`). Reused objects display a **`Reused via grant`** badge and remain read-only in the target workspace.

---

### 4.3 More Design Tools (`/design-tools`)

![More Design Tools showing Object Type Designer, Hierarchy, and Relationship Designer](./images/en/11_design_tools.png)

**Purpose:** Reference and schema inspection workspace with three tabs:
1. **Object Type Designer:** Lists every registered canonical object type (`System`, `Application`, `Service`, `Database`, `Gateway`, `Queue`, `Storage`, `Hardware`, etc.), visual category, and declared attribute schema.
2. **Object Hierarchy:** Displays the full authorized canonical containment tree from root domains down to nested internal sub-services and hardware components.
3. **Relationship Designer:** Displays every typed relationship definition, its default flow category, and its **Allowed source types → Allowed target types** enforcement rules.

---

## 5. Governance, Integrations & Failure Simulation

### 5.1 Technical Debt & Jira Assets (`/tech-debt`)

![Technical Debt Register and Jira Assets Inventory console](./images/en/12_technical_debt.png)

**Purpose:** Read-only governance integration linking Jira technical debt issues and Jira Assets inventory records to canonical Explorer objects without ever writing back to Jira or overwriting Explorer architecture facts.

> **Fixture-First Notice:** In development/pilot environments without an approved corporate Jira instance (`OQ-07`, `OQ-16`, `OQ-17`), this module runs against a 100% synthetic fixture connector with zero external network calls.

**Two Tabs & Strict Governance Rules:**
1. **Technical Debt Register:**
   - Displays deduplicated post-authorization KPIs: **Active debt**, **Critical / High**, **Overdue**, **Deferred / Accepted risk**, and **Known principal cost** (`Unknown ≠ 0` is called out explicitly so missing cost estimates are never treated as `$0`).
   - Filter by **Severity**, **Lifecycle status**, **Category**, search text, or **Include resolved**.
   - **Lifecycle integrity rules:**
     - `Deferred` and `AcceptedRisk` items remain counted as **Active**—deferring debt never marks it resolved.
     - Completing 100% of remediation tasks while an issue is still in `Validation` does **not** auto-resolve the debt until Jira itself moves the issue to `Resolved`.
     - Remediation task progress counts only authorized eligible tasks (e.g., `2/5 · 40%`); items with `0` eligible tasks display **`N/A`** instead of `0%` or `100%`.
   - Click any row to expand **Business impact**, **Validation evidence**, **Cost breakdown**, and **Authorized remediation tasks**.
2. **Jira Assets Inventory & Sync:**
   - **Dry-run validation (`Dry-run`)** previews `Mapped`, `Conflict`, and `Unmapped` records without writing a single database row.
   - **Conflict preservation:** When Jira Assets lists a different owner than Explorer (e.g., `AST-1003`), the item is flagged `Conflict` while Explorer's authoritative canonical owner remains **untouched**.
   - **Key-rename idempotency:** Items are keyed by immutable `(jira_instance_id, external_id)` so renaming `TDM-101 → TDM-901` updates in place with zero duplicates.
   - **Outage safety:** If the Jira source is unreachable, previously synced records are preserved and marked **Stale**—never marked resolved.

---

### 5.2 Live Status & Checks (`/live-status`)

![Live Status & Checks console showing Operational, Degraded, Unknown, and Unmonitored states](./images/en/13_live_status.png)

**Purpose:** Optional, central read-only monitoring adapter console and check-mapping registry.

> **Architecture Mode Remains Default:** Live Status is strictly **opt-in**. Disabling the adapter (`Integrations:LiveStatus:Enabled=false`) or experiencing a monitoring outage never impairs core architecture browsing, editing, or maps. No direct host probes, network scans, SSH, or remediation are ever performed.

**Normalized Status Logic (Zero Default "Healthy"):**
| Status | Meaning |
| --- | --- |
| **Operational** | Fresh mapped check(s) reporting normal operation within configured TTL. |
| **Degraded** | Fresh mapped check(s) reporting degraded performance or partial capacity. |
| **Unavailable** | Fresh mapped check(s) reporting service outage. |
| **Maintenance** | Fresh mapped check(s) reporting planned maintenance window. |
| **Unknown** | Check data is **expired (past TTL)**, unrecognized, or the monitoring adapter is experiencing an outage. *Never treated as healthy.* |
| **Unmonitored** | No monitoring check is mapped to this canonical object. |

- **Multi-Check Rollup:** When multiple checks map to one object, worst-case precedence applies: `Unavailable > Degraded > Unknown > Maintenance > Operational`.
- **Two Tabs:**
  - **Object Status Snapshot:** Search/filter by normalized status, inspect explicit `Observed at` and `Fetched at` UTC timestamps + TTL age, and test fixture scenarios (`Baseline`, `All Stale`, `Adapter Outage`).
  - **Check Mappings:** Authorized Editors/Admins can link or unlink external monitoring check IDs and freshness TTLs to canonical objects in a decoupled table without touching canonical object row versions or published diagrams.

---

### 5.3 Disaster Simulator (`/simulator`)

![Disaster Simulator showing Jira Node 01 failure causing Redundancy Degraded on Nginx Proxy](./images/en/14_disaster_simulator.png)

**Purpose:** Isolated, deterministic "what-if" failure impact simulator evaluated strictly against explicit `DependencyRule` quorum rules.

**Non-Negotiable Simulation Rules:**
1. **Zero Arrow or Containment Inference (`AC-010`):** Drawing a visual communication arrow or placing an object inside a parent **never** propagates failure automatically. For example, failing `DB-BACKUP-VAULT` (which has backup arrows but no hard dependency rule) produces **zero** impact on upstream applications.
2. **Explicit Quorum Model (`ALL`, `ANY`, `K_OF_N`; `Required` vs. `Optional`):**
   - Example (`AC-017` — *Jira Data Center Two-Node Quorum*): `GW-ENG-PROXY` depends on `{APP-JIRA-NODE-01, APP-JIRA-NODE-02}` with quorum `ANY` (1-of-2 required).
     - Fail **Node 01 only** → `GW-ENG-PROXY` becomes **`Redundancy Degraded`** (amber dashed border) because Node 02 still satisfies the 1-of-2 quorum.
     - Fail **Node 01 + Node 02** → `GW-ENG-PROXY` becomes **`Unavailable`** (red dashed border).
3. **Acyclic Hard Dependencies (`AC-019`):** Cyclic communication graphs remain valid in the catalog, but creating a cycle in hard `DependencyRule` definitions is rejected server-side (`422`).
4. **`Unknown` Is Never Healthy (`AC-020`) & Fail-Closed Hidden Providers (`AC-024`):**
   - Marking a required provider as **`Unknown`** (or when a rule includes a restricted/unauthorized provider you cannot see) evaluates the dependent as **`Unknown`** without leaking hidden object IDs, names, counts, or paths.
5. **Precedence Order:** `Unavailable > Unknown > Redundancy Degraded > Optional Degraded > Assumed Baseline`.
6. **Completely Isolated:** Runs against published snapshots with zero network requests and zero canonical writes. Click **Reset to Architecture Mode** at any time to clear the simulation overlay.

**Three Tabs:**
- **Run Simulation:** Pick a published diagram scope (or cross-domain scope), toggle objects as **Assumed Failed** or **Unknown**, click **Evaluate simulation**, inspect the dashed canvas badges + KPI cards + per-rule **Rule Evidence** table, and optionally **Save scenario**.
- **Dependency Rules:** Inspect existing explicit quorum rules and (for authorized Editors/Admins) create or delete rules with automatic cycle verification.
- **Saved Scenarios:** Replay saved failover scenarios (e.g., *Jira Primary Node Failover*) with one click.

---

## 6. Executive Presentations (`/presentations`)

![Presentation Fullscreen Player displaying Pinned v2 release with Sensitive Mode Forced OFF](./images/en/15_presentation_player.png)

**Purpose:** Build and present structured executive walkthroughs pinned to **exact immutable published releases** (`AC-034`).

**Key Guarantees & Workflow:**
- **Pinned Immutable Releases:** Each slide references an exact `builder_releases.id` snapshot (e.g., `Pinned · v2`). Ongoing draft edits in the Architecture Builder **never** alter or disrupt your prepared slides.
- **Sensitive Mode Forced OFF (`AC-034`):** Fullscreen presentation playback always enforces **Sensitive Mode Forced OFF** so restricted fields can never be projected onto a conference room screen by accident.
- **Optional Failure Simulation Overlay per Slide:** Attach a saved simulation scenario to any slide (e.g., Slide 2 showing *Jira Node 01 Failover — Quorum Resilience*) to demonstrate architectural resilience live alongside speaker notes.
- **Fullscreen Playback Controls:**
  - Click **Play fullscreen** on any presentation deck.
  - Navigate slides with **← Previous** / **Next →** buttons or `ArrowLeft` / `ArrowRight` keyboard keys.
  - Press `Escape` or click **Exit presentation (Esc)** to return cleanly to the Presentation Builder.

---

## 7. Administration, Security & Audit

### 7.1 System Settings (`/admin-settings`)

![System Settings showing security posture, sensitive reveal session, and sanitized JSON export](./images/en/16_system_settings.png)

**Purpose:** Central security posture dashboard and governance controls for authorized users and administrators.

**Four Core Panels:**
1. **Live Security Posture:** Displays active authentication mode (`Development Synthetic Stub` vs. `Corporate OIDC`), HTTPS metadata status, **DB Audit Immutability Trigger (`Active`)**, **HTTP Security Headers & CSP (`Active`)**, **Sensitive Export Policy (`Disabled by default — AC-027`)**, and **Sensitive Reveal Policy** (explicit grant + TTL or Step-up MFA).
2. **Sensitive Data Reveal Session (`AC-022` / `AC-023`):** Authorized users with `Restricted`+ clearance can activate a time-limited, audited reveal session by entering an audit justification reason, view remaining session expiry, and click **Hide & revoke session** at any time.
3. **Sanitized Versioned JSON Export (`AC-027`):** Downloads a server-reauthorized JSON snapshot of your accessible workspaces, canonical objects, relationships, and published diagrams. **Sensitive fields and unpublished drafts are excluded by default**, and every export is recorded in the immutable audit log.
4. **Cross-Workspace Reuse Grants (`AC-026`):** Administrators can inspect all active reuse grants and **Revoke grant** with immediate effect across the catalog, Enterprise Map, Dependency Explorer, and historical published releases.

---

### 7.2 Audit Log (`/admin-audit`)

![Immutable Audit Log viewed by Auditor identity showing filtered audit rows](./images/en/17_audit_log.png)

**Purpose:** Tamper-evident, append-only security and governance audit trail.

**Security & Separation-of-Duties Logic (`AC-036`):**
- **Strict Role Restriction:** Accessible **only** to `Auditor` (e.g., `auditor-sec` / *Lilit Grigoryan*) and workspace `Admin` (`admin-sec` / *David Martirosyan*) identities. Standard `Viewer` and `Editor` accounts receive a server-enforced HTTP `403` denial (which is itself logged as a `Denied` audit event).
- **Database-Level Immutability:** Protected by PostgreSQL trigger `trg_audit_events_immutable` blocking `UPDATE` and `DELETE` at the database engine level.
- **Zero Secret Leakage:** Captures UTC timestamp, actor ID, authentication scheme, action (e.g., `CREATE_OBJECT`, `PUBLISH_DIAGRAM`, `SENSITIVE_REVEAL_GRANTED`, `EXPORT_ARCHITECTURE_JSON`, `REVOKE_REUSE_GRANT`), target, outcome (`Allowed` / `Denied`), redacted details, and `X-Correlation-Id`—never storing sensitive values or credentials.
- **Filtering:** Filter by **Action**, **Outcome**, **Actor**, or search by keyword / `Correlation ID`.

---

## 8. Scheduled Roadmap Capabilities (`/roadmap`)

Three governance modules are visibly marked in the sidebar with open governance decision badges (`OQ-15`, `OQ-18`, `OQ-19`) and are intentionally **not** fabricated with fake behavior until approved:

- **Business Impact Analysis (`OQ-19`):** Structured RTO/RPO impact scoring and service tiering.
- **AS-IS / TO-BE (`OQ-18`):** Planned target-state architecture proposals cleanly isolated from current published AS-IS facts.
- **Documentation Workspace (`OQ-15`):** Rich architecture documentation pages and scanned attachments (`OQ-10`).

---

## 9. Keyboard Shortcuts & Role Matrix

### Keyboard Shortcuts

| Shortcut | Where It Works | Action |
| --- | --- | --- |
| `Ctrl+K` / `Cmd+K` | Everywhere (or Object Library) | Opens Global Search (or focuses Catalog search) |
| `Escape` | Modals, Presentation Mode, Fullscreen Player | Closes modal or exits presentation mode without losing state |
| `ArrowLeft` / `ArrowRight` | Presentation Fullscreen Player | Previous / Next slide |
| `Tab` + `Enter` / `Space` | All views & Graph Canvases | Keyboard navigation & node/edge selection |

### Role & Permission Summary

| Role | View Published Maps & Details | Edit Catalog, Drafts, Rules & Presentations | Publish Four-Eyes Drafts | Reveal Sensitive Fields | Manage Reuse Grants | View Audit Log |
| --- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Viewer** (`viewer-core`) | Authorized workspaces & clearance only | No | No | No | No | No (`403`) |
| **Editor** (`editor-core`, `editor-payments`) | Authorized workspaces & clearance | Own editable workspaces | Direct publish or Submit/Approve (distinct reviewer) | Only if granted + clearance | No | No (`403`) |
| **Admin** (`admin-sec`) | Authorized workspaces & clearance | Yes | Yes (distinct reviewer for four-eyes) | Yes (audited) | Yes | Yes |
| **Auditor** (`auditor-sec`) | Read-only audit oversight | No | No | No | No | **Yes (dedicated)** |
