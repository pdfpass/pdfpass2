# Acceptance controller setup and recovery

The controller in [`tools/acceptance-controller`](../tools/acceptance-controller) is a dependency-free Node.js implementation of the #56 trusted integration boundary. It is **inactive** in this candidate. Do not create credentials, change live rulesets, enable the workflows or activate the replacement policy during candidate delivery. Those steps require separate owner configuration and activation authority after independent acceptance and protected integration.

## Architecture and trust boundary

- GitHub Issues hold owner authorization, executor claim, independent verdict, integration and post-integration records. Hidden `pdfpass2-acceptance:v1` JSON blocks make the binding machine-readable; human summaries remain inspectable.
- A dedicated repository-scoped GitHub App is the only identity allowed to emit `Acceptance Gate` or merge. Coding agents and independent verifiers receive no App private key or controller environment access.
- `acceptance-trigger.yml` receives newly created issue comments. It authenticates the verdict author and forwards only validated verdict metadata to `acceptance-controller.yml` on `main`.
- `acceptance-controller.yml` uses the trusted `main` SHA, a serialized non-cancelling concurrency group and a short-lived installation token. It does not check out candidate code or execute candidate scripts. It validates all evidence twice, creates/updates one App-owned check, and calls the protected merge API with the expected head SHA.
- `acceptance-post-integration.yml` reacts to the real `Verification` `push` completion on `main`. The post-integration operation verifies the integration SHA/tree, run and all four applicable jobs before updating the issue record. It never closes the issue or dispatches subsequent work.
- The controller uses only GitHub APIs and Node built-ins. It has no vendor-specific agent dependency, package install, always-on service or paid component. GitHub-hosted Actions is the existing trusted deployment boundary.

## Minimal GitHub App

Create a new GitHub App owned by `pdfpass`, for example `pdfpass2-acceptance`. Use a random webhook secret and disable webhooks; issue/workflow events are delivered by GitHub Actions, not an external endpoint. Install it **only** on `pdfpass/pdfpass2`. Record the App ID, client ID, slug and installation ID without exposing the private key.

Repository permissions:

| Permission | Access | Reason |
|---|---|---|
| Actions | Read and write | Read Verification runs/jobs; dispatch the trusted controller after authenticated triggers. |
| Administration | Read | Read effective rulesets, required-check sources and bypass actors. No write. |
| Checks | Read and write | Read the six checks; create/update only `Acceptance Gate`. |
| Contents | Read and write | Read trusted configuration/commits/refs; perform protected PR merge. No direct update is permitted by the update restriction. |
| Issues | Read and write | Read issue specifications/comments; write integration/post-integration evidence. |
| Metadata | Read | Mandatory repository metadata access. |
| Pull requests | Read and write | Read candidate/base/files; merge through the protected PR API. |

No organization permissions, workflows permission, environments permission, self-hosted runners or secrets access are required. The token-minting steps request only the operation-specific subset. Installation tokens expire automatically and are revoked by the pinned token action at job completion. Never place the App key in a coding-agent environment, repository file, candidate workflow, issue, log or pull request.

Create a GitHub Actions environment named `acceptance-controller`. Restrict its secrets/variables to the trusted App administration path and prevent executor access. Set:

- Secret `PDFPASS2_ACCEPTANCE_APP_PRIVATE_KEY`: the App PEM private key.
- Variable `PDFPASS2_ACCEPTANCE_APP_CLIENT_ID`: the App client ID.
- Variable `PDFPASS2_ACCEPTANCE_ACTIVATED`: leave unset or `false` until explicit activation; set `true` only after qualification and the positive authorization record. Every controller job checks this flag before minting a token.

Do not add an environment approval requirement for routine controller jobs: that would reintroduce manual per-candidate acceptance. Protect the environment administratively instead, and audit its effective access before activation.

## Trusted configuration

After the governance candidate is integrated, copy `tools/acceptance-controller/config.example.json` to `tools/acceptance-controller/config.json` through a separately authorized trusted-main configuration change. Set:

- `policySha` to the exact active `main` commit containing the approved policy/controller; workflows reject a different trusted SHA.
- `appId`, `appSlug` and `appLogin` from the installed App.
- `ownerLogins` to authenticated owner identities allowed to issue bounded authorizations.
- `verifierLogins` to authenticated identities independent of every executor they verify. Do not use a shared executor/verifier account.
- `qualityRulesetName: PDFPass2 main quality` and `updateRulesetName: PDFPass2 main integration only`.
- The six existing checks with App IDs `2193792` (`kilo-code-bot`) and `15368` (`github-actions`). Do not rename or remove them.
- `requiredPrerequisites` and `allowedDeferrals` only as the approved policy requires. Deferrals must also appear in the owner authorization and verifier verdict; none are granted by default.

The workflows read configuration from `GITHUB_SHA` on trusted `main`, not from the candidate. Configuration changes therefore require the normal protected governance route and fresh policy binding; they cannot be supplied by a candidate at runtime.

## Protected main configuration

Validate repository plan and REST ruleset support before making changes. The current public repository exposes repository rulesets and the six checks. If the required update rule, Integration bypass actor, `pull_request` bypass mode, strict status policy or App source binding is unsupported, stop as `BLOCKED`; do not substitute native auto-merge or weaken checks.

Create/update two **separate** repository rulesets targeting `~DEFAULT_BRANCH`:

1. **`PDFPass2 main quality`** — active; no bypass actors; restrict deletion and non-fast-forward; require a pull request; require strict/up-to-date branches; require exactly these seven contexts and sources:
   - `Kilo Code Review` — App `2193792`.
   - `Kilo review gate`, `Portable tests (windows-2025)`, `Portable tests (ubuntu-24.04)`, `Portable tests (macos-15)`, `Windows solution and host tests` — App `15368`.
   - `Acceptance Gate` — the new App's actual ID.
2. **`PDFPass2 main integration only`** — active; `update` rule; exactly one bypass actor: the dedicated Integration/App with `pull_request` mode. This bypass applies only to the update restriction, never to the quality ruleset.

Preserve the existing quality rules until the replacement is ready; do not open a protection gap during transition. Read back both complete rulesets and every effective actor privilege. Confirm the executor cannot merge, directly update `main`, forge an App check or bypass either ruleset. Confirm the App cannot bypass quality controls and that its merge fails when any required check is absent/stale/unsuccessful. Owner exceptions require separate explicit authority and must preserve required gates; emergency disable/pause is preferable to bypass.

## Evidence and routine flow

All records use `schema: 1` inside:

```text
<!-- pdfpass2-acceptance:v1
{ ...canonical JSON... }
-->
```

Common candidate-bound fields are `repository`, `issue`, `issueUpdatedAt`, `policySha`, `authorizationId`, `authorizationUpdatedAt`, `attempt`, `pr`, `baseSha`, `headSha`, `tree`, `actor`, `issuedAt` and `expiresAt`. The comment's authenticated GitHub author must equal `actor`; text claiming an identity is insufficient.

1. **Owner authorization (`kind: authorization`)** precedes implementation. It identifies destination, eligible issues, allowed paths, executor logins, maximum attempts/PRs, prerequisites, explicit deferrals, hold/pause state and integration/post-integration grants. It is bound to issue/policy/authorization revisions, not to an unborn candidate SHA. An attempt-specific claim binds the candidate later.
2. **Executor claim (`kind: claim`)** contains `authorizationId`, `attempt`, `pr` and `headSha`, published by the authenticated executor. The controller requires one matching claim and counts claims against the authorization's attempt limit. Local durable attempt storage and the serialized controller remain mandatory.
3. **Independent verdict (`kind: verdict`)** contains `verdict: VERIFIED`, `executorLogin`, `prOrdinal`, every original `Done when` criterion (`D1`, `D2`, … with exact text), criterion evidence or authorized `DEFERRED`, native QA outcomes, revision-specific review evidence and all six check IDs/conclusions. `REJECTED`/`INCONCLUSIVE`, missing criteria, self-issued verdicts and stale evidence cannot integrate.
4. On a newly created valid verdict comment, the trigger dispatches integration on trusted `main`. The controller validates current authorization, unique claim, holds, limits, prerequisites, scope, exact base/head/tree, review, checks and both rulesets. It emits `Acceptance Gate` and merges with `sha: headSha`. No owner acceptance comment or merge click occurs.
5. **Integration (`kind: integration`)** records verifier comment ID, Acceptance Gate run ID, App merge actor, merge SHA/tree and pending post-integration state. The real main Verification push triggers the post-integration operation. Only an actual successful run and four applicable jobs produce `POST-INTEGRATION VERIFIED`; dependencies remain held until then.

Issue edits, new verdicts/authorizations, base/head/tree changes, stale comments and changed policy invalidate acceptance. A new candidate requires fresh checks/review/verdict and a new authorized correction claim where applicable. The controller does not auto-retry, close issues, release holds or dispatch further work.

## Local deterministic verification

Use Node 24 or newer; no dependency installation is needed:

```bash
npm test --prefix tools/acceptance-controller
node --check tools/acceptance-controller/bin/run.js
node --check tools/acceptance-controller/bin/trigger.js
node --check tools/acceptance-controller/bin/post-integration-trigger.js
```

The mocked fixtures cover valid acceptance, missing/stale authority, holds, expiry/exhaustion, scope/experiments, prerequisites, duplicate/concurrent evidence, forged/self-issued verdicts, stale revisions, incomplete criteria/deferrals, all adverse check outcomes, protection mismatches, premature closure, expected-head merge, uncertain recovery and failed/missing post-integration CI. These are deterministic unit/fixture results, not live qualification.

## Isolated qualification and activation

Under **separate owner authority**, use a harmless isolated repository/fixture with the same App trust model and no production credentials. Demonstrate only the minimum safeguards:

1. Effective executor/App/verifier identity separation; executor cannot read the key, forge the App check, merge or bypass protection.
2. A real independent verdict on a harmless PR produces the App-owned seventh check and automatic protected merge with no owner acceptance/merge action.
3. The merge triggers a real successful main Verification push run and post-integration issue evidence. Preserve sanitized run/check/comment IDs and exact SHAs/trees.
4. Negative live checks confirm wrong-source/stale/failed evidence cannot merge. Unavailable plan/API capabilities are `BLOCKED`, never `PASS`.

After the candidate itself is independently verified, accepted and integrated under the old policy, the owner may explicitly activate the positive authorization record and enable the three controller workflows. Activation, configuration and qualification are distinct from publication and candidate delivery. #39 and subsequent work remain held.

## Pause, disable and rollback

- **Immediate pause:** disable `Acceptance Trigger`, `Acceptance Controller` and `Acceptance Post-integration Trigger` in GitHub Actions, or remove the App installation. Keep both rulesets active. In-flight jobs are serialized and non-cancelling; inspect their outcome before assuming no merge occurred.
- **Evidence/verdict stop:** set the effective owner authorization `pause: true` or `hold: true`, or expire it through the authorized record. The controller re-reads authority immediately before merge and fails closed.
- **Rollback activation:** set the authorization record back to `NOT AUTHORIZED` through the protected governance route and disable the workflows. Existing integrated code/history is not rewritten. Legacy/individually authorized delivery remains subject to its own compatible contract.
- **Remove privileges:** uninstall the App and rotate/revoke its private key if exposure is suspected. Do not add owner bypass or disable quality checks. Restore the prior inactive configuration through a protected change.
- **Uncertain operation:** read the PR, merge commit, `main` ref, check runs and issue integration record before any retry. If merged, reconcile and run only missing post-integration verification; never repeat the merge blindly. Failed/missing main CI blocks dependencies and requires separate recovery authority.

Operator pause/disable behavior is tested locally by the hold/pause, stale-authority, duplicate-evidence and uncertain-merge fixtures. Actual GitHub disable/readback must be demonstrated during separately authorized isolated qualification; it is not claimed by this candidate.
