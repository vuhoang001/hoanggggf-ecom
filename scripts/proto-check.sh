#!/usr/bin/env bash
# buf lint, then buf breaking against a baseline branch ($PROTO_BASE_BRANCH, default main).
# Locally the breaking step is skipped when the baseline branch does not exist. In CI it must exist.
set -eu
cd "$(dirname "$0")/.."

command -v buf >/dev/null || { echo "proto-check: FAIL: buf not found. Run 'mise install'." >&2; exit 1; }

buf lint
echo "proto-check: buf lint OK"

base=${PROTO_BASE_BRANCH:-main}
if git rev-parse --verify -q "refs/heads/$base" >/dev/null 2>&1; then
  buf breaking --against ".git#branch=$base"
  echo "proto-check: buf breaking OK (against $base)"
elif [ "${CI:-}" = "true" ]; then
  echo "proto-check: FAIL: baseline branch '$base' not found in CI" >&2
  exit 1
else
  echo "proto-check: buf breaking SKIPPED (no local '$base' branch; run 'git init' and commit to main)"
fi
