# Sequential gated-PR authorization record

This owner-designated record supports [sequential gated-PR execution](kilo-execution.md) under [AGENTS.md](../AGENTS.md). It is authoritative only on `main` after separate owner authorization, independent review and protected integration of the governance candidate, followed by explicit controller activation. A candidate cannot authorize itself. A positive replacement must pin independently reviewed policies on authoritative `main` and cannot contradict stricter issue terms. The retained path preserves existing links.

A future protected grant pins the authenticated owner issue record and preallocates the ordered issue/attempt/branch slots described in the [controller evidence contract](acceptance-controller.md#evidence-and-routine-flow). This transition contains no machine-readable grant.

## Transition record — NOT AUTHORIZED

| Field | Value |
|---|---|
| Repository / destination | `pdfpass/pdfpass2` / `main`; `pdfpass/PDFPass` remains read-only. |
| Authorization ID / policy revision | No active replacement ID or approved execution policy SHA. A future positive record must name both and the exact authorization revision used by the controller. |
| Scope / eligible issues | None. The #56 governance/controller candidate does not authorize product work, lab activity, release, credentials, live rulesets or automation activation. |
| Actors and allowed actions | No implementation, dispatch, PR/CI trigger, correction, acceptance, merge or progression granted here. Read-only planning/review remains possible. A future record must identify owner, executors, independent verifiers, trusted App and permitted operations/evidence routes. |
| Limits / spend / deadlines / validity | Zero attempts, corrections, concurrent attempts, PRs and spend; no execution window or wait deadline. A future record must give explicit bounds for each. |
| Stop conditions | No active approval; unverified safeguards; hold/pause; stale/conflicting authority/evidence; expired/depleted limits; unmet prerequisites/checks; uncertain claim/action. Fail closed. |
| Native QA | No deferral grant here. A future record must identify issue, criterion, timing and retained milestone/release evidence. Existing results/deferrals remain historical evidence; no requirement is dropped. |
| Routine acceptance / integration | Inactive. After activation, one bounded owner authorization covers independent machine acceptance and App-only protected merge for eligible candidates; no routine per-candidate owner acceptance or merge. The candidate cannot activate this itself. |
| Closure / release | No closure or release granted. Closure needs separate authority (which may be a standing bounded grant); release remains separately governed. |

If and only if the owner separately approves and integrates this transition through the protected governance route, it retires `PROD-BATCH-F-001` **prospectively**. It does not activate a replacement batch. Until then, use authoritative `main` and the policy already in force. Preserve the [pre-#54 authorization](https://github.com/pdfpass/pdfpass2/blob/2715ff006c683a64591884702328b07d55534870/docs/kilo-batch-authorization.md) and [execution policy](https://github.com/pdfpass/pdfpass2/blob/2715ff006c683a64591884702328b07d55534870/docs/kilo-execution.md), and the [pre-#56 execution policy](https://github.com/pdfpass/pdfpass2/blob/cfe54cc06b79b1ae957d6e03a19c45b0661d177d/docs/kilo-execution.md), for historical verification at each attempt's original revisions.

**HOLD: [#39](https://github.com/pdfpass/pdfpass2/issues/39) and subsequent work remain held from dispatch.** Preserve the [existing BLOCKED disposition](https://github.com/pdfpass/pdfpass2/issues/39#issuecomment-7737820602). Resumption requires a separately verified owner decision under an effective replacement authorization and demonstrated safeguards, including independent verdict and App-only integration. No policy merge, green check, recovered capability or controller deployment releases this hold or activates automation, VASE, releases or website dispatch.
