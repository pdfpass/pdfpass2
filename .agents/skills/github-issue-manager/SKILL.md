---
name: github-issue-manager
description: "Draft or deliver explicitly requested PDFPass2 GitHub issues from approved requirements; verify publication separately from execution."
---

# github-issue-manager

Project-scoped PDFPass2 instructions. Resolve repository-relative paths from the Git root. The applicable revision of `AGENTS.md` governs; loading this skill grants no authority.

1. Check repository, target issue or new issue scope, applicable `AGENTS.md` and execution contract. Preserve approved wording, acceptance criteria and prerequisites. Draft by default, using ordinary Markdown and explicit dependency links.
2. Before any authorized write, verify the authenticated route, exact fields and possible triggers including labels, assignments, mentions, comments and issue creation. If publication could dispatch and that is not authorized, stop. Never use a different route to bypass a hold.
3. Verify that a matching record does not already exist. For a batch, map each dependency to its actual issue before writing the dependent. On an uncertain send, read back before retrying.
4. For an authorized write, read back the exact issue and fields; report links, partial results and whether execution was actually observed. Publication is not execution approval.
