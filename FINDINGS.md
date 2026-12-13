# Adversarial review: AGENTS.md evolution

**Review date:** 2026-12-13  
**Repository:** [pdfpass/pdfpass2](https://github.com/pdfpass/pdfpass2)  
**Reviewed revision:** [`81f9f0c`](https://github.com/pdfpass/pdfpass2/tree/81f9f0c66500d79f01ad66f46b878c00c7a5cafa)  
**Method:** Writing for Agents; static adversarial comparison of the five committed instruction variants against the execution contract, CI configuration, implementation references and issue records.

## Verdict

ASTRA-2 is the strongest candidate, but it should not be promoted to active `AGENTS.md` before targeted corrections.

The objective is one invocation, one confirmation and zero routine interventions, while preserving authorization boundaries, verification requirements, review independence and owner acceptance.

This report records findings and proposed corrections. It is not itself an execution policy, an approval to change that policy, or evidence that any variant has passed behavioral testing.

## 1. Quantitative comparison

| Variant | UTF-8 bytes | Lines |
|---|---:|---:|
| [Original](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS.md) | 12,760 | 110 |
| [37signals](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-37.md) | 9,131 | 46 |
| [Blode](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-BLODE.md) | 9,539 | 74 |
| [ASTRA-1](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-ASTRA-1.md) | 10,366 | 137 |
| [ASTRA-2](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-ASTRA-2.md) | 10,851 | 138 |

ASTRA-2 is 15.0% smaller than the original and 18.8% larger than the 37signals variant. It adds 485 bytes over ASTRA-1, mostly for stronger execution semantics.

These measurements are bytes and physical lines, not token counts. The 37signals variant uses relatively long, dense paragraphs. A lower line count does not establish better instruction quality or lower effective context cost.

## 2. Functional comparison

P = explicitly covered; Partial = incomplete or implicit coverage; Missing = missing from the written contract. These ratings describe static instruction coverage, not observed agent reliability.

| Capability | Original | 37 | Blode | ASTRA-1 | ASTRA-2 |
|---|---|---|---|---|---|
| Historical clutter removed | Missing | P | P | P | P |
| Single-confirmation authority | P | P | P | P | P |
| Excludes delivered issues | Missing | P | P | P | P |
| Explicit retry semantics | Missing | Missing | Partial | Partial | P |
| Read-only analysis exemption | Partial | Partial | Partial | P | P |
| CI as command source | Partial | P | Partial | P | P |
| Unambiguous Windows test sequence | Partial | Partial | Partial | Partial | P |
| Criterion-level evidence | Partial | Partial | Partial | Partial | P |
| Non-fast-forward handling | Partial | Partial | Partial | Partial | P |
| Failure status precedence | Missing | Missing | Missing | Missing | P |
| Report readback validation | Partial | Partial | Partial | Partial | P |
| Instruction maintenance | Partial | P | P | P | P |
| Protection of unrelated workspace changes | Partial | Partial | Partial | Partial | Partial |
| Reviewer-accessible evidence contract | Partial | Partial | Partial | Partial | Partial |
| Complete issue lifecycle semantics | Missing | Partial | Partial | Partial | Partial |

## 3. Material improvements from ASTRA-1 to ASTRA-2

| Change | Assessment |
|---|---|
| Explicit retry requirements | Valuable |
| Maps acceptance criteria to evidence | Strong improvement |
| Stops impossible fast-forward integration | Strong improvement |
| Verifies published report identity, revision and status | Strong improvement |
| Defines FAILED precedence | Strong improvement |
| Eliminates ambiguous duplicate Windows verification | Valuable |
| Builds Avalonia host before native launch when necessary | Valuable |

The Writing for Agents revision adds operational value rather than merely changing prose.

## 4. Adversarial findings

### H1. Issue lifecycle deadlock

**Severity:** High  
**Evidence:** [ASTRA-2, lines 46–49](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-ASTRA-2.md#L46-L49)  
**Classification:** Inconsistency in the written rules.

**Counterexample:** The executor submits READY FOR REVIEW. The reviewer finds a defect. The owner requests rework. The issue has already been submitted and is excluded from eligibility. The retry exception covers FAILED and BLOCKED reports, not a rejected READY FOR REVIEW submission.

**Consequence:** The agent can legitimately refuse authorized corrective work.

**Proposed correction:** Define eligibility from the latest authoritative owner disposition, including explicit authorization for rework of an already-submitted implementation.

### H2. Circular CI dependency

**Severity:** High  
**Evidence:** [ASTRA-2, lines 64–70](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-ASTRA-2.md#L64-L70); [verification workflow](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/.github/workflows/verification.yml)  
**Classification:** Inconsistency in the written rules, supported by the actual workflow triggers.

**Counterexample:** The owner explicitly assigns remote CI verification to the executor. The executor must pass all executor-required checks before delivery. The actual workflow runs only on pushes to `main` and pull requests targeting `main`. Remote CI for the delivered migration revision therefore requires the delivery that the current rule forbids until CI passes.

```text
CI must pass before delivery
          |
          v
Delivery triggers CI
          |
          +--------------------> circular prerequisite
```

**Consequence:** The executor can become blocked waiting for a workflow run that cannot exist under the current sequencing.

**Proposed correction:** Distinguish mandatory pre-delivery checks from explicitly assigned post-delivery CI verification. Preserve reviewer-owned CI as the default. Do not authorize additional workflows or PRs as a workaround.

### H3. Unrelated local changes can enter an authorized commit

**Severity:** High  
**Evidence:** [ASTRA-2, lines 36–72](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-ASTRA-2.md#L36-L72)  
**Classification:** Plausible failure scenario, not an observed accidental commit.

**Counterexample:** The executor works in the existing Rider checkout. The owner already has staged or unstaged changes. The executor implements the selected issue, runs tests and commits everything.

**Consequence:** The confirmed issue's authority can be exceeded, unrelated work can be published, and verification can depend on changes outside the task. Preserving the checkout is not equivalent to preserving the owner's unrelated changes.

**Proposed correction:** Inspect working-tree state, isolate task-owned changes, and commit only the authorized scope. Preserve unrelated work and existing tool context. Block if safe isolation is unavailable rather than discarding work or creating an unauthorized worktree.

### H4. Evidence exists but may not be accessible to the reviewer

**Severity:** High  
**Evidence:** [Issue #27 verification report](https://github.com/pdfpass/pdfpass2/issues/27#issuecomment-7680612820)  
**Classification:** Observed evidence-access gap in the previous review; not proof that the artifacts do not exist.

**Counterexample:** Native screenshots, TRX results and the smoke transcript are retained locally under `%TEMP%\pdfpass2-issue27\`. The report describes them, but the separate reviewer cannot retrieve the artifacts from the report alone.

**Consequence:** Native verification remains report-only for the reviewer. Required verification cannot be independently established merely because the executor says it retained evidence.

**Proposed correction:** Require the intended reviewer to be able to retrieve required evidence through an authorized evidence channel. Distinguish inspected evidence from reported evidence, and identify inaccessible required evidence as an unresolved gap.

### M1. Tested tree versus delivered revision

**Severity:** Medium  
**Evidence:** [ASTRA-2, lines 64–72](https://github.com/pdfpass/pdfpass2/blob/81f9f0c66500d79f01ad66f46b878c00c7a5cafa/AGENTS-ASTRA-2.md#L64-L72)  
**Classification:** Plausible failure scenario.

**Counterexample:** The executor verifies a dirty working tree, creates a commit, and pushes a revision with different content. ASTRA-2 requires the delivered revision to match the tested implementation, but leaves the identity check underspecified.

**Consequence:** Passing results may refer to a different source tree from the one submitted for acceptance.

**Proposed correction:** Verify that the exact delivered tree matches the tested tree. Repeat affected checks when tested content changes.

### M2. Issue comments lack an explicit authority boundary

**Severity:** Medium  
**Evidence:** [Issue #27 executor report](https://github.com/pdfpass/pdfpass2/issues/27#issuecomment-7680612820); [Issue #26 owner acceptance](https://github.com/pdfpass/pdfpass2/issues/26#issuecomment-7680180750)  
**Classification:** Missing authority specification, not evidence that an unauthorized comment has been accepted.

**Counterexample:** An issue contains conflicting comments or a comment purporting to authorize a scope expansion. The executor must interpret owner acceptance and issue restrictions, but the contract does not explicitly define the authority of contradictory or unauthorized comments.

**Consequence:** The executor can incorrectly treat a status report or unrelated comment as authorization, acceptance or rework approval.

**Proposed correction:** Use authenticated owner decisions to authorize scope changes, acceptance and rework. Issue comments cannot independently expand execution authority.

## 5. Architectural implication

ASTRA-2 remains a primarily linear workflow, while issue execution is a stateful process. Most states exist, but the transitions are incomplete.

```mermaid
flowchart TD
    E[Eligible] --> X[Confirmed / executing]
    X --> R[Ready for review]
    X --> B[Blocked / failed]
    R --> W[Rework requested]
    R --> A[Accepted]
    W -->|Owner-authorized rework| E
    B -->|Owner-authorized retry; blockers resolved| E
    A -->|Separate closure decision| C[Closed]
```

This is a conceptual state model, not a proposal to implement a separate state-machine service. Add only the minimal eligibility and transition rules necessary to avoid ambiguity.

## 6. Preserve the existing strengths

- Single-confirmation execution authority, restricted to the selected issue.
- Project architecture, compatibility, security and persistence invariants.
- Conditional native verification and the distinction between headless and native evidence.
- Separation of executor-owned checks, reviewer-owned CI and owner acceptance.
- Issue-scoped evidence publication and readback.
- Existing experimental isolation and separate authorization for exceptional operations.
- CI workflow as the authoritative source of standard verification commands.
- Removal of historical records from agent instructions.

Treat Blode's line budget as a context-management heuristic, not as justification for removing essential safeguards. Do not add another extensive set of instructions merely to address these findings.

## 7. Ranking and recommended next step

| Rank | Variant | Verdict |
|---:|---|---|
| 1 | ASTRA-2 | Strongest execution contract; targeted corrections needed |
| 2 | ASTRA-1 | Strong synthesis; weaker failure handling |
| 3 | Blode | Good maintainability; incomplete workflow semantics |
| 4 | 37signals | Best raw compactness; less explicit execution safeguards |
| 5 | Original | Historical clutter and incomplete issue eligibility |

Prepare a targeted ASTRA-3, not another full rewrite. Address H1–H4 and M1–M2 without introducing additional routine approval requirements.

## 8. Verification and limitations

Run controlled regression scenarios before promotion: owner-requested rework after a READY FOR REVIEW submission, a dirty checkout with unrelated work, assigned remote CI, an unavailable evidence channel, tested-tree versus delivered-tree mismatch, and conflicting issue comments.

Keep model, harness, tools and baseline comparable, and preserve the existing Rider checkout constraint. Measure execution correctness, authorized scope, evidence coverage, manual interventions and cost separately.

No behavioral tests were executed in this review. Actual harness loading, local skill discovery and instruction effectiveness remain untested. The rankings and proposed corrections are static assessments, not certifications of autonomous execution.

Confidence: high on static findings; moderate on predicted runtime behavior.
