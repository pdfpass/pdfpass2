# Remote native verification

Use the same ready-for-review PR from [manual issue execution](issue-execution.md) for required noninteractive native checks on unavailable platforms, review and protected integration. This procedure does not grant authority. The separate [inactive sequential route](kilo-execution.md) has its own role and delivery rules.

## Preflight

- Map each required check to a local or remote route before confirmation. Run required locally available checks locally. Confirm that the existing [Verification workflow](../.github/workflows/verification.yml) runs the required check on the required OS using suitable isolated fixtures; see [native credential checks](native-credential-checks.md) when applicable. Check workflow enablement, PR trigger, runner eligibility, Actions restrictions, branch rules, and triggered workflows for unauthorized side effects. Confirm read access to run, job and log evidence. Do not probe permissions with a test PR or change credentials, workflows or repository settings.
- Hosted noninteractive CI (including Linux Xvfb) does not replace explicitly local checks, interactive desktop and OS-shell checks, Windows Sandbox or release gates. Block before starting if a required route is unavailable. Complete applicable local and interactive checks before the push, and list pending remote checks in the pre-push evidence.

## Inspect PR evidence

1. Identify the run triggered by the official PR. Check the event, workflow path and revision, PR number, head branch, full head and base SHAs, and actual checkout SHA in the job logs. Record run and job links, checkout SHA and tree, required steps, conclusions and sanitized evidence (actual relevant output or accessible logs). If a job uses a synthetic merge commit, compare its Git tree with the exact candidate tree; a mismatch, stale checkout or missing evidence does not count.
2. Require successful conclusions for each required job and applicable step; justify only workflow-defined inapplicable skips. Inspect Linux Secret Service and the Xvfb Avalonia launch/close check, macOS Keychain, and any additional issue-required native checks where applicable. Retain the evidence for independent review. Apply the [manual PR deadline and status rules](issue-execution.md#5-deliver-and-verify-the-pr); do not rerun or change the candidate without separate authority.
