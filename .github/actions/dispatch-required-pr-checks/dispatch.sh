#!/usr/bin/env bash
set -euo pipefail

: "${GH_TOKEN:?GH_TOKEN is required}"
: "${REF:?REF is required}"

workflows=(
  "check-provider-models.yml"
  "pr-license-headers.yml"
  "pr-validation.yml"
  "pr-build-hash-validation.yml"
  "pr-version-validation.yml"
  "ci-dotnet-tests.yml"
)

for workflow in "${workflows[@]}"; do
  if [[ ! -f ".github/workflows/$workflow" ]]; then
    echo "Skipping $workflow because it is not present on $REF"
    continue
  fi

  args=(workflow run "$workflow" --ref "$REF")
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
done
