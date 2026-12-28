# Codex development skill pack — setup and review

Scope: developer tooling only; no application feature, milestone advancement, stack decision, external service or production integration is approved by this change.

## Inventory and installation status

| Tool / source | Kind | Status in this branch | Fit for this project (1–10) |
|---|---|---|---|
| [Ponytail](https://github.com/DietrichGebert/ponytail) | Coding discipline skill / optional hook plugin | Project-local, opt-in text adaptation included (MIT) | 9 — simplify implementation without cutting required checks |
| [Unslop](https://github.com/heydamir/unslop) | UI design review skill | Project-local text adaptation included (CC BY 4.0); not the full plugin | 9 — polish graph UI after implementation exists, preserving DEC-03 |
| [SkillSpector](https://github.com/NVIDIA/SkillSpector) | Security scanner CLI | Local installation pending; scan before additional installs or merging this pack | 10 — skill supply-chain review |
| [Elephant-Goldfish Model](https://github.com/google/elephant-goldfish-model) | Multi-context design/review plugin | Pending local plugin review and installation | 9 — independent review of ADRs and acceptance criteria; requires real fresh-context reviewers |
| [Agent Reach](https://github.com/Panniantong/Agent-Reach) | Internet research CLI and skill | Pending separate sandbox/egress and optional-channel review | 5 — public research only, never private project content or session credentials |
| [Lemo-Opuscar](https://github.com/lemomo-ai/lemo-opuscar) | Code-rendered film/style toolbox | Pending license/dependency review; use separate demo project | 4 — presentation/demo videos, not core graph-UI development |
| [Free LLM APIs](https://github.com/mnfst/awesome-free-llm-apis) | Provider discovery and API configuration skill | Candidate only; exact Instagram source unconfirmed; provider activation not approved | 3 — synthetic external model experiments only, no bank data |

An alternate Free LLM API candidate is [nejib1/Free-LLM](https://github.com/nejib1/Free-LLM). Confirm the original source before selecting one. A provider catalog is not an unlimited Codex entitlement.

The original twelve project skills and their role routing remain authoritative. The two additional project-local skills are deliberately text-only, have no lifecycle hooks, no executable scripts, and do not access external services. Their upstream revisions and licenses are recorded inside their folders. The Unslop adaptation is not a substitute for the complete upstream bundle if its optional media/snapshot tools are needed.

## Windows / VS Code

After the owner reviews and merges this PR, use the integrated PowerShell terminal in the repository. Check for uncommitted changes before pulling or switching branches.

```powershell
Set-Location 'C:\Projects\Infrastructure Explorer'
git status --short
git pull --ff-only
codex --version
Get-ChildItem .agents\skills -Directory | Select-Object Name
```

Start a fresh Codex thread; verify that the skill picker lists `ponytail` and `unslop`, alongside the original twelve. Invoke explicitly with `$ponytail` (lite mode) and `$unslop`. A typical prompt is "Use $ponytail to simplify this milestone's approved scope; preserve all acceptance gates." For UI work: "Use $unslop to audit the implemented screen, preserving graph semantics, corporate design and behavior."

Before merge, review this branch locally instead of pulling it into main:
```powershell
git fetch origin setup/codex-skill-pack
git switch --track origin/setup/codex-skill-pack
```
If a local branch already exists, switch to it after checking its state; do not overwrite local changes.

## Security-first external tool rollout

1. Use an approved, isolated development machine or sandbox with no production access, browser sessions, bank credentials or real topology.
2. Verify official publisher, license, current release and exact commit; stage upstream bundles outside discovered skill directories. Inspect SKILL.md, scripts, installer dependencies, hooks, MCP configurations, personas, network destinations and permission requests. No blind execution of README commands or downloaded installers.
3. Install SkillSpector via the reviewed NVIDIA package version. Official usage:
```powershell
uv --version
# Pin the version approved by the reviewer rather than a floating latest release.
# Example syntax: uv tool install --python 3.13 "skillspector==<approved-version>"
skillspector --version
skillspector scan .agents/skills/ponytail --no-llm
skillspector scan .agents/skills/unslop --no-llm
```
`uv` must already be installed from an approved source. Static scanning avoids semantic LLM submission but may perform vulnerability database lookups; verify network policy and scan only synthetic/public material. Scanner results are advisory, not a security approval. Record version, reviewed hashes, findings, reviewer, and approval. [NVIDIA guidance](https://docs.nvidia.com/skills/scanning-agent-skills/).

4. For full upstream Unslop, stage and scan the full bundle first. Only after review, replace the adaptation with the approved full skill directory under `.agents/skills/unslop/` on a new PR, retaining license/attribution. The upstream Codex installer accepts the repository skill path, but project placement must be verified. Do not install extra Playwright/browser/ffmpeg dependencies until their approved milestone requires them.

5. For the full EGM plugin, review its repository, all bundled resources and capabilities, then run these official Codex CLI commands separately in the approved environment:
```powershell
codex plugin marketplace add google/elephant-goldfish-model
codex plugin add egm@egm
```
Start a fresh session and verify EGM is actually listed. Invoke for draft/review of synthetic architecture documents. If fresh-context native subagents are unavailable, do not claim independent review. [Codex integration](https://github.com/google/elephant-goldfish-model/blob/main/docs/codex.md).

6. Optional full Ponytail plugin (not needed for this project-local copy): official commands are `codex plugin marketplace add DietrichGebert/ponytail` and `codex plugin add ponytail@ponytail`. This installs lifecycle hooks and can affect other projects; do not approve/trust hooks automatically. Avoid duplicate skill names.

7. Agent Reach: follow the [official install guide](https://github.com/Panniantong/Agent-Reach/blob/main/docs/install.md) only after the approved source release, dependencies and default channels are reviewed. The published guide uses `uv tool install https://github.com/Panniantong/Agent-Reach/releases/latest/download/agent-reach.zip` then `agent-reach setup`; pin the reviewed release, rather than latest, in an approved isolated profile. Do not use the unrelated same-named PyPI package. Do not share existing browser cookies, credentials or private repo information. Verify `agent-reach version`.

8. Lemo-Opuscar: review [official license](https://github.com/lemomo-ai/lemo-opuscar/blob/main/LICENSE) and separate terms for third-party materials; latest license mixes MIT code and non-commercial documentation with additional film-making permissions. Use only for authorized synthetic demonstration videos in a separate workspace. Do not bring film assets, rendering dependencies, audio samples or extra MCP services into Infrastructure Explorer.

9. Free LLM API skill: after the user confirms the source, review the actual skill, reference files and provider terms. Do not configure any secret, model router, fallback API, external endpoint, or data forwarding for this repository unless separately approved. Free tiers have provider-specific limits and data policies.

## Acceptance checks

- Confirm only two new text skills, their license files, and tooling documentation/routing changes are in this PR.
- Validate frontmatter, skill names, paths and upstream attribution.
- Review all new instructions against AGENTS.md and DEC-03.
- Run the local SkillSpector scans after its reviewed installation and record results prior to merge; no such scan has yet been run.
- Confirm the skill picker sees both new project skills; check only on synthetic requests.
- No application code or runtime tests are added or claimed. M2 remains gated by existing approval decisions.
