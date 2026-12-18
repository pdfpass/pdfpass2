---
name: writing-for-agents
description: "Draft or revise PDFPass2 agent instructions, skill entrypoints or referenced guidance. Not for activating skills, changing permissions or rewriting project policy."
---

# writing-for-agents

Project-scoped PDFPass2 instructions. Resolve repository-relative paths from the Git root. The applicable revision of `AGENTS.md` governs; loading this skill grants no authority.

1. Identify the document, runtime, exact trigger, desired behavior and binding rules in `AGENTS.md`. Check first-party runtime documentation for frontmatter, discovery and relative paths.
2. Keep one source per rule. Put the trigger, authority boundary, essential checks and stopping conditions in the entrypoint. Link only reachable, conditional material and say when to read it. Do not invent a skill-call API.
3. Compare the proposed text against binding intent: preserve requirements, constraints, exclusions and evidence needed to prove completion. Name concrete regression cases and distinguish static review from observed behavior.
4. Return the draft or explicitly authorized patch, limits and regression checks. Do not install, activate or promote skills or adjust permissions on the strength of the draft.
