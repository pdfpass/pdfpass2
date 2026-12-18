---
name: change-engineering
description: "Scope a PDFPass2 design change, resolve a domain term, or turn an approved design into a bounded task. Not for implementation, issue publication, or acceptance."
---

# change-engineering

Project-scoped PDFPass2 instructions. Resolve repository-relative paths from the Git root. The applicable revision of `AGENTS.md` governs; loading this skill grants no authority.

1. Read the applicable revision of `AGENTS.md`, the relevant code/tests and accepted decisions. Identify the outcome, affected behavior, invariants, uncertainty and what is out of scope.
2. Compare the smallest viable options (including no change where useful). Separate observed causes from hypotheses. If a material cause is unknown, propose a bounded investigation rather than an implementation guess.
3. Return a recommendation, decision draft or task specification. For a task include goal, context, constraints, measurable acceptance criteria, dependencies and applicable source revisions. Split only if sequencing or independent verification justifies it.
4. Label proposals and accepted decisions separately. A design approval is not permission to publish, implement or dispatch. Keep authority separate from the task text.
