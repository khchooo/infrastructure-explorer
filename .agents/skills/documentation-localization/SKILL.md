---
name: documentation-localization
description: >-
  Owns user and developer documentation, i18n translation key structure, and
  English/Armenian/Russian (EN/HY/RU) terminology consistency for
  Infrastructure Explorer. Use when updating README/runbooks, designing
  translation catalogs, verifying EN/HY/RU copy, or documenting reference
  datasets. Don't use for backend API implementation or security reviews (use
  backend-api or security-review instead).
---

# Documentation & Localization

Keep repository documentation clear, concise, and synchronized with reality, and maintain consistent English (`EN`), Armenian (`HY`), and Russian (`RU`) UI terminology.

## When to Use

- Creating or updating developer docs, `README.md`, user guides, runbooks, and synthetic example walkthroughs (including the Enterprise AI Agent reference product).
- Defining i18n key naming conventions, locale files, and terminology glossaries across `EN`, `HY`, and `RU` (`M5`).
- Reviewing UI labels, status badges (`Architecture Mode`, `Draft`, `Published`, `Unknown`, `Unmonitored`), and help text for clarity and accurate localization.

## Inputs to Inspect

- `AGENTS.md`, `README.md`, `docs/PROJECT_BRIEF.md`, `docs/MILESTONES.md`, and `docs/IMPLEMENTATION_STATUS.md`
- `docs/TECHNICAL_REQUIREMENTS.md` (§19 Glossary, `OQ-11`)
- `reference/Infrastructure_Explorer_Concept_v4.html` (existing `EN`/`HY`/`RU` label cues — inspect read-only)
- Current UI strings and locale resource files (once frontend exists)

## Work Steps

1. Keep documentation truthful to what actually exists in the repository; label proposed capabilities, assumptions, and open decisions explicitly.
2. Maintain a single canonical glossary for core domain terms across `EN`, `HY`, and `RU` (e.g., Canonical Object, Architecture Builder, Enterprise Map, Dependency Explorer, Draft, Published, Source Diagram, Logical Flow, Unknown, Unmonitored, Sensitive Data).
3. Organize translation keys hierarchically by domain/screen (e.g., `nav.*`, `builder.*`, `map.*`, `explorer.*`, `detail.*`, `status.*`) with zero untranslated fallback leakage for supported locales.
4. Check layout resilience for longer Armenian and Russian strings (avoid truncation or broken buttons on desktop and mobile widths).
5. Verify cross-file links, file paths, and setup commands so every referenced document or script actually exists and works.

## Expected Outputs

- Updated user/developer documentation (`README.md`, guides, glossary) aligned with current milestone reality.
- Structured `EN`/`HY`/`RU` translation catalogs and missing-key/consistency check results.
- Clear walkthrough notes for the synthetic Enterprise AI Agent reference product.

## Done Checks

- All file paths and cross-references in modified docs resolve to existing repository files.
- `EN`, `HY`, and `RU` locale catalogs contain matching key sets with consistent banking/architecture terminology and no placeholder lorem ipsum.
- Documentation never claims unimplemented features as live or includes real bank details.

## When to Hand Off

- Hand off missing i18n hooks, hardcoded copy, or text-overflow layout issues to `frontend-graph-ux`.
- Hand off ambiguous domain definitions or acceptance wording to `business-analysis` or `graph-data-model`.
- Hand off locale parity verification to `qa-review` and final milestone documentation review to `project-lead`.
