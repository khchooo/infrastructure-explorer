# First Codex Cloud task — M0 only

Copy the prompt below into the task after selecting the private repository and approved development environment.

---

Act as the lead software architect and full-stack engineering agent for Infrastructure Explorer, an internal Enterprise IT Architecture, Knowledge Management and Governance Platform.

Read AGENTS.md, README.md, docs/TECHNICAL_REQUIREMENTS.md, docs/GOVERNANCE_ROADMAP.md, docs/DECISIONS.md, docs/IMPLEMENTATION_STATUS.md and reference/Infrastructure_Explorer_Concept_v4.html. Inspect the repository before changes. Treat the HTML as visual reference, not production code or verified infrastructure. The technical specification is a proposed baseline, and the governance extension records later proposals. Do not silently approve open decisions. Use the milestone numbering in Technical Requirements §16.

Start M0 only. Identify established requirements, assumptions, conflicts and blockers. Propose the repository structure, framework versions, dependency licenses and repeatable build/test approach. React/TypeScript, React Flow, .NET, PostgreSQL and Keycloak are proposed, not approved. Implement only reversible synthetic-data project foundation (frontend shell, graph abstraction/spike if feasible, formatting/linting/type checking, tests, setup documentation). Use a dark blue dotted canvas, category-colored cards and glowing logical-flow animations as visual direction. No mandatory monitoring, no implied live health. Do not implement the full builder, persistent domain schema, production authorization or real Jira integration in this task. Do not connect to Bank systems or use real infrastructure data. Do not deploy externally or commit secrets. Respect the environment network restrictions; report dependency install failures rather than bypass controls.

Run actual build/lint/typecheck/tests relevant to changes. Record commands, outcomes and any unexecuted checks. Update docs/IMPLEMENTATION_STATUS.md and record proposed decisions in docs/DECISIONS.md. Report changed files, requirement IDs, actual tests, risks, unresolved decisions and the next M1 scope. Stop for human review. Do not merge or deploy automatically.

---

Review the diff and test results. Accept changes only after checking the requirements and security boundaries. Retain approved changes in Git so future cloud tasks can use them.
