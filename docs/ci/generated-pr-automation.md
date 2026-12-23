# Generated pull request automation

Generated low-risk maintenance PRs can run protected CI and merge without manual workflow approval when they are created by a dedicated GitHub App instead of the workflow `GITHUB_TOKEN`.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `.github/workflows/chore-update-provider-models.yml`, `.github/workflows/chore-update-provider-models-on-push.yml`, `.github/workflows/chore-update-model-verification-template.yml` |
| **Since Version** | Unreleased |
| **Last Updated** | 2026-12-23 |
| **Documentation Maintainer** | Devin AI |

---

## Why Read This?

GitHub intentionally puts `pull_request` workflows for `github-actions[bot]`-created PRs into an approval-required state when the PR is created or updated with the repository `GITHUB_TOKEN`. Branch rulesets cannot bypass that security boundary. GitHub documents a GitHub App installation token or PAT as the supported way for automation-created PRs to trigger normal workflows.

Use this runbook when configuring or rotating the credentials for SmartHopper's generated PR automation.

---

## End-User Guide

### One-time GitHub App setup

1. Open the pre-filled organization app registration page:
   [Register SmartHopper PR Automation](https://github.com/organizations/architects-toolkit/settings/apps/new?name=SmartHopper%20PR%20Automation&description=Creates%20generated%20maintenance%20pull%20requests%20so%20normal%20pull-request%20checks%20can%20run%20without%20manual%20workflow%20approval.&url=https%3A%2F%2Fgithub.com%2Farchitects-toolkit%2FSmartHopper&public=false&webhook_active=false&contents=write&issues=write&pull_requests=write).
   Review the pre-filled values before submitting; the app name may be adjusted if GitHub reports a conflict.
2. Use a clear name such as `SmartHopper PR Automation`.
3. Set the homepage URL to `https://github.com/architects-toolkit/SmartHopper`.
4. Disable webhooks if the registration form offers that option. This app does not receive webhooks.
5. Grant only these repository permissions:
   - **Contents:** Read and write
   - **Issues:** Read and write
   - **Pull requests:** Read and write
   - **Metadata:** Read-only (mandatory)
6. Do not grant the **Workflows** permission. Generated maintenance branches should not modify workflow files.
7. Create the app, then install it only on `architects-toolkit/SmartHopper`.
8. In the app settings, copy the **Client ID** and generate a new private key.
9. In `architects-toolkit/SmartHopper`, open **Settings → Secrets and variables → Actions**:
   - Create repository variable `SMARTHOPPER_AUTOMATION_APP_CLIENT_ID` containing the app Client ID.
   - Create repository secret `SMARTHOPPER_AUTOMATION_APP_PRIVATE_KEY` containing the complete PEM private key, including the `-----BEGIN ...-----` and `-----END ...-----` lines.
10. Keep the existing `MODEL_AUTOMATION_TOKEN` review credential. It must belong to a different actor from the PR-author GitHub App; an approval from the PR author does not satisfy review protection.

No branch-ruleset change is required. Required checks, review requirements, and the merge queue remain unchanged.

### Validate the configuration

The next generated low-risk PR should show:

- the GitHub App as the pull-request author;
- normal `pull_request` workflow runs rather than only manually dispatched runs;
- no **Approve workflows to run** banner;
- the existing guarded approval and rebase auto-merge behavior.

If the app is not configured correctly, token generation fails before the PR is created and the workflow run reports the authentication failure.

Existing PRs created before this setup may retain approval-required workflow runs created by the old
`GITHUB_TOKEN` events. For those transitional PRs, either approve their workflows once manually or close
them and let the next automation run recreate the generated branch and PR.

---

## Developer Reference

Configured workflows use this pattern immediately before `peter-evans/create-pull-request`:

```yaml
- name: Create automation PR token
  if: vars.SMARTHOPPER_AUTOMATION_APP_CLIENT_ID != ''
  id: automation-pr-token
  uses: actions/create-github-app-token@v3
  with:
    client-id: ${{ vars.SMARTHOPPER_AUTOMATION_APP_CLIENT_ID }}
    private-key: ${{ secrets.SMARTHOPPER_AUTOMATION_APP_PRIVATE_KEY }}
```

The PR creation token then falls back to `GITHUB_TOKEN` when the app is not configured:

```yaml
token: ${{ steps.automation-pr-token.outputs.token || secrets.GITHUB_TOKEN }}
```

When an app token is present, manual `workflow_dispatch` duplication of required checks is skipped because normal `pull_request` checks start automatically. When the fallback token is used, `chore-update-provider-models.yml` dispatches the required checks from a final orchestration job instead of from every provider/target matrix job. The orchestration job processes only generated PRs updated by the current scan and admits at most four active macOS-heavy validation workflow runs (`.NET CI` plus PR build/hash validation, normally two generated branches) before waiting. This preserves the compatibility fallback without turning one full provider scan into a burst of macOS runner requests that hosted capacity cannot acquire.

---

## Architecture & Design

The automation separates two identities:

| Identity | Responsibility |
| --- | --- |
| GitHub App PR author | Creates and updates generated branches/PRs so normal `pull_request` checks can start. |
| Distinct review credential (`MODEL_AUTOMATION_TOKEN`) | Supplies the guarded machine approval for strictly generated, low-risk diffs. |

This separation preserves the ruleset requirement that the latest push is approved by a different actor. It also keeps branch protection, exact-path guards, risk classification, required checks, and merge-queue enforcement intact.

Do not replace this design with `pull_request_target` for generated PRs. `pull_request_target` executes in the trusted base-repository context and is inappropriate as a workflow-approval bypass.

---

## Rotation and rollback

To rotate credentials, generate a new private key in the GitHub App settings and update `SMARTHOPPER_AUTOMATION_APP_PRIVATE_KEY`. Delete the old key after a successful automation run.

To roll back without deleting the app, clear the `SMARTHOPPER_AUTOMATION_APP_CLIENT_ID` repository variable. Workflows then fall back to `GITHUB_TOKEN`; GitHub may again require manual approval for bot-created `pull_request` workflows.

---

## References

- [GitHub: when `GITHUB_TOKEN` triggers workflow runs](https://docs.github.com/en/actions/concepts/security/github_token)
- [GitHub: create a GitHub App token in Actions](https://github.com/actions/create-github-app-token)
- [GitHub: automatically merging a pull request](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/automatically-merging-a-pull-request)
