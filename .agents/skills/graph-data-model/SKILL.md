---
name: graph-data-model
description: >-
  Owns canonical object identifiers, object types, containment hierarchy, typed
  directional relationships, draft and published versions, upstream/downstream
  traversal, and relationship provenance for Infrastructure Explorer. Use when
  designing graph entities, invariants, query semantics, or synthetic seed
  datasets. Don't use for HTTP endpoint wiring or frontend rendering (use
  backend-api or frontend-graph-ux instead).
---

# Graph Data Model

Protect the integrity of the canonical infrastructure graph, its versioned publication semantics, and cross-diagram relationship provenance.

## When to Use

- Defining or evolving canonical object schemas, object types, API catalog entities, and typed directional relationships.
- Designing draft vs. published version snapshots, immutable release manifests, or provenance links back to source diagrams.
- Specifying traversal rules (upstream/downstream filtering, branch expansion, cycle detection, and isolated dependency simulation rules).
- Designing synthetic seed datasets (including the Bambuchabank baseline and Enterprise AI Agent reference product).

## Inputs to Inspect

- `AGENTS.md` (canonical identity, containment, provenance, and simulation invariants)
- `docs/PROJECT_BRIEF.md` and `docs/DECISIONS.md` (`OQ-01`, `OQ-02`, `OQ-08`, `OQ-09`, `OQ-12`)
- `docs/TECHNICAL_REQUIREMENTS.md` (§4, §8, §9, §14)

## Work Steps

1. Enforce one canonical object identity per infrastructure/application entity; model diagram placements as references carrying only layout/view state.
2. Keep four concepts strictly separate: (a) containment hierarchy, (b) typed directional relationships, (c) visual presentation grouping, and (d) provided/consumed API catalog metadata.
3. Model draft and published diagram revisions so published releases are immutable, cross-diagram views (`Enterprise Map`, `Dependency Explorer`) query published data only, and every cross-diagram edge retains its `source_diagram_id` and `source_release_id` provenance.
4. Define explicit invariants: acyclic containment hierarchy, valid relationship endpoint types, no dangling references on placement removal, and distinct reuse vs. clone semantics (clone creates a new ID and never copies grants, external IDs, or secrets).
5. Define deterministic graph traversal contracts (upstream, downstream, depth-limited branch expansion, cycle-safe traversal for communication graphs, and explicit rule evaluation for simulation without inferring impact from arrow direction alone).
6. Keep external inventory IDs (Jira Assets) and monitoring check mappings decoupled from canonical object facts.

## Expected Outputs

- Logical entity/relationship specification and invariant ruleset.
- Draft/publish snapshot and provenance data contracts.
- Traversal query semantics and synthetic seed graph definitions.

## Done Checks

- Removing a diagram placement or local edge leaves canonical objects and unrelated diagrams intact.
- Cross-diagram relationships always resolve to published versions and link back to their originating source diagram.
- Hierarchy cycles, dangling endpoints, and silent overwrites of published releases are impossible under the defined invariants.
- Seed datasets are 100% synthetic and validate against all model constraints.

## When to Hand Off

- Hand off physical schema, constraints, migrations, and API DTOs to `backend-api`.
- Hand off visual node/edge rendering, expansion controls, and source-diagram deep links to `frontend-graph-ux`.
- Hand off Jira Assets / debt / API mapping keys to `integrations` and monitoring check mapping keys to `live-status`.
- Hand off graph invariant and edge-case test suites to `qa-review`.
