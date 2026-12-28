---
name: unslop
description: >-
  Audit and polish Infrastructure Explorer UI when explicitly requested, using
  a product-specific visual review process derived from Unslop. Preserve
  approved graph semantics, corporate identity, accessibility and functionality.
license: CC-BY-4.0
---

# Unslop — Infrastructure Explorer adaptation

Adapted from Damir Sokolovsky (@heydamir), [Unslop](https://github.com/heydamir/unslop/tree/86c7e48a902b3ebab404a79489efdf16ae068773), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
This is a shortened, project-specific text-only adaptation; it omits upstream
scripts, reference media, external connectors and video generation. It is not
the complete upstream distribution.

## Boundaries

Read root AGENTS.md, the frontend-graph-ux skill, approved design decisions and
the active milestone before editing. Do not alter the reference prototype,
domain model, authorization, workflows, application content or data merely to
improve the appearance. Preserve DEC-03's dark navy dotted canvas,
category-coded nodes and meaningful logical-flow visual cues; decorative
effects are distinct from semantic graph styling. Do not invent status,
traffic or topology. Use synthetic fixtures only. No remote snapshots, uploads,
external AI requests, tool installation or network access from this skill.

## Review workflow

1. Inspect the relevant implemented screen and source; where available,
   capture a local synthetic preview. Identify concrete problems, preferably
   with location and evidence, instead of assuming the interface needs redesign.
2. State the design direction: who uses the screen and why, its visual tone,
   what should draw attention, and how it fits the existing corporate identity.
   Ask for approval before material redesign unless already authorized.
3. Perform targeted passes:
   - Spacing: align repeated rows, panels, controls and graph detail metadata;
     favor the established spacing scale over arbitrary per-element values.
   - Color: keep chrome restrained; preserve domain colors and distinguish
     selection, direction, status and sensitivity using more than color alone.
   - Icons: use the existing component/icon system, consistent sizing,
     accessible names, and a readable distinction between actions and node types.
   - Copy: concise actionable labels, consistent terminology across EN/HY/RU,
     honest empty/error/unknown states, no misleading live-status claims.
   - Typography: hierarchy, text contrast, readable labels, long translation
     strings and numeric alignment; avoid arbitrary decorative headings.
   - Layout: maximize useful graph canvas; support zoom, focus, keyboard
     navigation, details, drill-back and edge readability at real viewport sizes.
   - Details: consistent focus, hover, selected, disabled, loading and error
     states; maintain access-control behavior across every view.
   - Visuals: use appropriate existing local assets and synthetic data only;
     never add irrelevant hero imagery or gratuitous decoration.
   - Motion: keep informative logical flow, support reduced motion, and
     remove decorative animation that competes with reading.
4. Render locally if possible and compare before/after, verify keyboard
   access, contrast, long EN/HY/RU labels, graph interactions and unchanged
   functional/security acceptance tests. If no implementation or runtime
   exists, produce a design audit only and label verification blocked.

## Output

Report concrete changes, preserved behavior, observed checks and unresolved
issues. Do not claim pixel or behavior verification without running it.
If a design is already working well, suggest only justified small improvements.
