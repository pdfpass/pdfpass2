# Sequential gated-PR authorization record

This is the owner-designated record for [sequential gated-PR execution](kilo-execution.md) under [AGENTS.md](../AGENTS.md). It is authoritative only on `main` after separate owner authorization, independent review and owner merge of the dedicated governance PR. A candidate cannot authorize itself. A later positive authorization must itself be separately owner-authorized and owner-merged through the protected route, and must not contradict stricter issue terms. The retained path preserves existing links.

## Transition record — NOT AUTHORIZED

| Field | Value |
|---|---|
| Repository / destination | `pdfpass/pdfpass2` / `main`; `pdfpass/PDFPass` remains read-only. |
| Authorization ID / policy revision | No active replacement ID or approved execution policy SHA. A future positive record must name both, pinning the applicable policies to an independently reviewed revision on authoritative `main`. |
| Scope / eligible issues | None. The #54 governance change does not authorize product work, lab activity, release, or automation changes. |
| Actors and allowed actions | No implementation, dispatch, PR/CI trigger, correction, acceptance, merge or progression granted by this record. Read-only planning/review remains possible under repository policy. A future record must list permitted identities/roles, operations and evidence routes explicitly. |
| Limits / spend / deadlines / validity | Zero attempts, corrections, concurrent attempts, PRs and spend; no execution window, wait deadline, or permission to start. A future record must give explicit bounds for each. |
| Stop conditions | No active approval; unverified minimum safeguards; explicit hold/stop; stale or conflicting authority/evidence; expired/depleted limits; unmet issue prerequisites or required checks; uncertain exclusive claim or action outcome. Fail closed. |
| Native QA | No carried-forward deferral grants authority here. Before relying on any allowed deferral, the future effective record must specify the issue, check, timing and retained milestone/release evidence. Existing verified results and recorded deferrals remain historical evidence; no native QA requirement is dropped. |

If and only if the owner separately approves and merges this transition through the protected governance PR route, this record retires `PROD-BATCH-F-001` **prospectively**. It does not activate a replacement batch. Until then, use authoritative `main` and the policy already in force. The prior authorization and contract are preserved at [the pre-transition authorization record](https://github.com/pdfpass/pdfpass2/blob/2715ff006c683a64591884702328b07d55534870/docs/kilo-batch-authorization.md) and [prior execution policy](https://github.com/pdfpass/pdfpass2/blob/2715ff006c683a64591884702328b07d55534870/docs/kilo-execution.md). Use the particular attempt's original authorization and policy revisions for historical verification; this record does not change previous evidence, accepted prerequisites or owner decisions.

**HOLD: [#39](https://github.com/pdfpass/pdfpass2/issues/39) and subsequent work remain held from dispatch.** Preserve the [existing BLOCKED disposition](https://github.com/pdfpass/pdfpass2/issues/39#issuecomment-7737820602). Resumption requires a separately verified owner decision under an effective replacement authorization and demonstrated minimum safeguards, including independent review and owner-only integration. No policy merge, change to QA timing, green check or recovered capability releases this hold or activates automation, VASE, releases or website dispatch.
