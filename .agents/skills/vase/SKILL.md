---
name: vase
description: "Handle an explicitly requested VASE planning or evidence-review task for PDFPass2. No VASE routing or dispatch by default."
---

# vase

Project-scoped PDFPass2 instructions. Resolve repository-relative paths from the Git root. The applicable revision of `AGENTS.md` governs; loading this skill grants no authority.

1. Identify whether the requested operation is analysis, draft, publication, dispatch or result review. Read `AGENTS.md`, the applicable execution contract, and the original approved VASE record or protocol supplied for the task. This entrypoint does not supply or activate a protocol version.
2. For a draft, keep the exact repo and baseline, scope, prerequisites, stop conditions and checkable acceptance criteria. For a review, bind findings to the submitted revision, original criteria and actual evidence; distinguish reported and observed results.
3. Keep publication, dispatch and product acceptance separately authorized and evidenced. If the exact protocol, trigger, qualified route or effective authority is missing, stop before a write or dispatch. Never change PDFPass2’s existing execution route or bypass an issue hold through VASE.
