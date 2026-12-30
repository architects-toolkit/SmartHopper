#!/usr/bin/env bash
set -euo pipefail

: "${GH_TOKEN:?GH_TOKEN is required}"
: "${REF:?REF is required}"
: "${GITHUB_REPOSITORY:?GITHUB_REPOSITORY is required}"

lightweight_workflows=(
  "check-provider-models.yml"
  "pr-license-headers.yml"
  "pr-validation.yml"
  "pr-version-validation.yml"
)

heavy_workflows=(
  "pr-build-hash-validation.yml"
  "ci-dotnet-tests.yml"
)

# Each heavy workflow starts a macOS build job. Admission is centralized here
# because every automation fallback uses this script; otherwise independent
# chore workflows can admit more macOS jobs than the hosted runner pool can
# supply, leaving the jobs to be abandoned without logs.
max_active_heavy_runs=${DISPATCH_MAX_ACTIVE_HEAVY_RUNS:-4}
capacity_poll_seconds=${DISPATCH_CAPACITY_POLL_SECONDS:-60}
dispatch_visibility_seconds=${DISPATCH_VISIBILITY_SECONDS:-20}

active_heavy_run_count() {
  local workflow count total
  total=0

  # Query each workflow directly. The repository-wide run list is dominated by
  # lightweight automation runs during scan bursts, so heavy active runs can be
  # paginated out of its first page exactly when admission control matters.
  for workflow in "${heavy_workflows[@]}"; do
    if gh api "repos/$GITHUB_REPOSITORY/actions/workflows/$workflow/runs?per_page=100" > "active-runs-$workflow.json" 2>/dev/null; then
      count=$(jq '
        [
          .workflow_runs[]
          | select(.status != "completed")
        ]
        | length
      ' "active-runs-$workflow.json")
      total=$((total + count))
    else
      echo "Warning: could not inspect active $workflow runs; assuming capacity is available" >&2
    fi
    rm -f "active-runs-$workflow.json"
  done

  echo "$total"
}

wait_for_heavy_capacity() {
  local active

  if (( max_active_heavy_runs <= 0 )); then
    return 0
  fi

  while true; do
    active=$(active_heavy_run_count)
    if (( active < max_active_heavy_runs )); then
      return 0
    fi

    echo "Waiting for heavy validation capacity for $REF ($active active, limit $max_active_heavy_runs)"
    sleep "$capacity_poll_seconds"
  done
}

dispatch_workflow() {
  local workflow=$1

  if [[ ! -f ".github/workflows/$workflow" ]]; then
    echo "Skipping $workflow because it is not present on $REF"
    return 0
  fi

  local args=(workflow run "$workflow" --ref "$REF")
  if [[ -n "${PR_NUMBER:-}" ]]; then
    args+=(-f "pr_number=$PR_NUMBER")
  fi
  if [[ -n "${BASE_REF:-}" ]]; then
    args+=(-f "base_ref=$BASE_REF")
  fi
  if [[ -n "${PR_TITLE:-}" ]]; then
    args+=(-f "pr_title=$PR_TITLE")
  fi

  echo "Dispatching $workflow for $REF"
  if ! gh "${args[@]}" 2>&1; then
    echo "Warning: Could not dispatch $workflow (may not have workflow_dispatch trigger or needs refresh)"
  fi
}

for workflow in "${lightweight_workflows[@]}"; do
  dispatch_workflow "$workflow"
done

for workflow in "${heavy_workflows[@]}"; do
  wait_for_heavy_capacity
  dispatch_workflow "$workflow"

  # Workflow runs are not visible to the API immediately after dispatch. Keep
  # concurrent fallback dispatchers from admitting the next heavy run too early.
  sleep "$dispatch_visibility_seconds"
done
