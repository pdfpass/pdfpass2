# PDFPass2 project skills

These instruction-only skills live in the PDFPass2 repository. They are task procedures, not agent roles or permission grants. Follow the applicable revision of [AGENTS.md](../AGENTS.md). Nothing here changes execution policy, a hold or a grant.

| Runtime | Project discovery | Example explicit invocation |
| --- | --- | --- |
| [Pi](https://docs.pi.dev/latest/skills) | `.agents/skills/` on versions supporting Agent Skills locations | `/skill:task-verification` |
| [Codex](https://learn.chatgpt.com/docs/build-skills#where-codex-loads-local-skills) | `.agents/skills/` | `$task-verification` or `/skills` |
| [Claude Code](https://code.claude.com/docs/en/skills#choose-where-skills-load) | `.claude/skills/`; each entrypoint loads its shared procedure by repository-relative path | `/task-verification` |

Five director skills are available for their named workflows: change engineering, GitHub issue management, task verification, writing for agents and skill evaluation. VASE is optional and requires an explicit request; the entrypoint does not qualify or enable any delivery route. These skills do not bundle GitHub access, Windows QA tools, private profile or handoff data, scripts, or connectors.

From the checked-out project root, start a fresh session in each runtime, list its discovered skills and resolve the exact project file (not a same-named personal copy). Invoke task verification in read-only mode and ask for the resolved entrypoint, shared procedure if applicable, and governing instruction path without modifying anything. Report discovery, opening and observed use separately. Do not run an issue, start QA or open a PR as part of this discovery check. A compatible runtime and project trust/settings are prerequisites.
