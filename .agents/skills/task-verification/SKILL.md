---
name: task-verification
description: "Independently assess an exact PDFPass2 candidate against the original issue and governing policy. Returns an advisory, read-only verdict, not acceptance or merge."
---

# task-verification

Project-scoped PDFPass2 instructions. Resolve repository-relative paths from the Git root. The applicable revision of `AGENTS.md` governs; loading this skill grants no authority.

1. Read `AGENTS.md`, the original approved issue and its applicable policy revision. Bind the review to the exact candidate SHA and distinguish submitted, accepted and integrated revisions. If the candidate or binding policy is ambiguous, ask or report the gap before judging.
2. Inventory every binding criterion, constraint and anti-goal before evaluating. Map each to evidence tied to the correct SHA and run. Separate inspected artifacts from executor claims. A green check for another SHA, an issue status or an assertion is not evidence for the candidate.
3. Report PASS, FAIL, BLOCKED or UNVERIFIED per criterion; give exact links, limitations and the smallest next step. Do not equate waived or deferred checks with passed checks. State whether reviewer independence is established.
4. Do not edit the candidate, rerun delegated work, write acceptance, merge, or dispatch. Report historical dispositions as historical and stop on revocation or contradictory material evidence.
