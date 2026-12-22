---
name: frontend-graph-ux
description: >-
  Designs and implements the Architecture Builder, Enterprise Map, Dependency
  Explorer, object detail views, visual graph styling, keyboard navigation,
  reduced-motion accessibility, and responsive layouts for Infrastructure
  Explorer. Use when building graph canvases, panels, filters, or interactive
  UI flows. Don't use for backend API persistence or translation glossary
  management (use backend-api or documentation-localization instead).
---

# Frontend Graph UX

Deliver an intuitive, presentation-grade graph experience inspired by `reference/Infrastructure_Explorer_Concept_v4.html` while keeping Architecture Mode clear, accessible, and strictly bound to server-authorized data.

## When to Use

- Implementing the visual Architecture Builder (create/reuse objects, typed directional connections, layout persistence, draft/publish controls).
- Implementing the Enterprise Map and Dependency Explorer (object-centered focus, upstream/downstream filtering, branch expansion, source-diagram links).
- Implementing the object detail view (internal direct-child services, external dependencies, provided/consumed APIs, and drill-back state).
- Adding keyboard interactions, reduced-motion support, responsive layouts, and localization hooks (`EN`/`HY`/`RU`).

## Inputs to Inspect

- `AGENTS.md` and `docs/PROJECT_BRIEF.md`
- `reference/Infrastructure_Explorer_Concept_v4.html` (visual direction only — never modify it)
- `docs/TECHNICAL_REQUIREMENTS.md` (§3, §5–§7, §14–§15)
- API contracts from `backend-api` and translation keys from `documentation-localization`

## Work Steps

1. Preserve Architecture Mode as the default: dark blue dotted canvas, category-colored cards, glowing logical-flow animations with clear logical-flow legend, and no default `Healthy` status badges.
2. Keep Selected-Object Detailed View scoped exclusively to authorized direct children/internal services; display external dependencies and provided/consumed APIs in distinct panels/tabs and preserve drill-back navigation state.
3. Build Enterprise Map and Dependency Explorer controls for object-centered inspection, upstream/downstream direction filters, incremental branch expansion, and clickable provenance links back to the originating published diagram.
4. Keep sensitive-data toggle OFF by default; request reveal explicitly from the backend only when authorized and clear transient revealed state on toggle-off, expiry, or logout.
5. Support keyboard navigation (node selection, builder add/connect, `Ctrl+K` search), `prefers-reduced-motion` static clarity (`AC-035`), responsive layouts, and externalized `EN`/`HY`/`RU` UI strings (no hardcoded user-facing copy).
6. Verify visual behavior and accessibility using automated UI/component tests and browser checks when a local dev server is running.

## Expected Outputs

- Modular frontend components for Builder, Enterprise Map, Dependency Explorer, and Object Detail views.
- Accessible keyboard, reduced-motion, and responsive behavior with externalized i18n keys.
- Component/e2e test coverage and visual verification notes.

## Done Checks

- `reference/Infrastructure_Explorer_Concept_v4.html` remains untouched.
- No hardcoded real infrastructure data, no default `Healthy` labels, and no client-only hiding of restricted payloads.
- Drill-down and back navigation preserve context; source-diagram links open the exact originating published diagram.
- Typecheck, lint, build, and UI tests pass cleanly.

## When to Hand Off

- Hand off missing query parameters, provenance fields, or DTO gaps to `backend-api` and `graph-data-model`.
- Hand off copy extraction and `EN`/`HY`/`RU` terminology review to `documentation-localization`.
- Hand off XSS/sanitization and sensitive-state clearing checks to `security-review`.
- Hand off end-to-end user journey and regression checks to `qa-review`.
