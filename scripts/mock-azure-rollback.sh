#!/usr/bin/env bash
# MOCK of an Azure rollback. It does NOT call Azure.
# It prints what a real rollback of an Azure Container App would do (re-point the app at the earlier,
# already-published image revision) and writes a rollback record.
#
# Usage: mock-azure-rollback.sh <environment-name: DEV|QA|STAGING|PROD> <image@digest> <version> <replaced-version> [output-dir]
#   image / version : the EARLIER release to go back to
#   replaced-version: the release being rolled back (informational; use "unknown" if not known)
# Writes: <output-dir>/rollback-<env>.json (default output-dir: $RUNNER_TEMP/mock-azure or /tmp/mock-azure)
set -euo pipefail

ENV_NAME="${1:?environment name required (DEV, QA, STAGING, PROD)}"
IMAGE="${2:?image reference required}"
VERSION="${3:?version to roll back to is required}"
REPLACED="${4:?version being replaced is required (or 'unknown')}"
OUT_DIR="${5:-${RUNNER_TEMP:-/tmp}/mock-azure}"
SUMMARY="${GITHUB_STEP_SUMMARY:-/dev/null}"

env_lc="$(echo "$ENV_NAME" | tr '[:upper:]' '[:lower:]')"
rg="rg-poc-$env_lc"
app="ca-poc-$env_lc"
actor="${GITHUB_ACTOR:-local}"
run_url="${GITHUB_SERVER_URL:-https://github.com}/${GITHUB_REPOSITORY:-owner/repo}/actions/runs/${GITHUB_RUN_ID:-0}"

mkdir -p "$OUT_DIR"
record="$OUT_DIR/rollback-$env_lc.json"

jq -n \
  --arg env "$ENV_NAME" --arg rg "$rg" --arg app "$app" \
  --arg image "$IMAGE" --arg to "$VERSION" --arg from "$REPLACED" \
  --arg actor "$actor" --arg run "$run_url" --arg at "$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
  '{
    mock: true,
    note: "MOCK: nothing was sent to Azure. This is what a real rollback would do.",
    environment: $env,
    target: { type: "Azure Container Apps", resourceGroup: $rg, containerApp: $app },
    rollback: { from: $from, to: $to, image: $image, rebuilt: false },
    steps: [
      "Keep the failed revision for diagnosis (traffic weight 0)",
      "Point the container app at the earlier image (same bytes that passed every stage before)",
      "Send 100 percent of traffic to that revision",
      "Run the health checks"
    ],
    requestedBy: $actor,
    requestedAt: $at,
    workflowRun: $run
  }' > "$record"

echo "[MOCK AZURE] Rolling $ENV_NAME back: $REPLACED -> $VERSION (no rebuild)"
echo "[MOCK AZURE] az containerapp update --name $app --resource-group $rg --image $IMAGE"
echo "[MOCK AZURE] az containerapp ingress traffic set --name $app --resource-group $rg --revision-weight latest=100"
echo "[MOCK AZURE] Rollback record written to $record"

{
  echo "### Mock Azure rollback: $ENV_NAME"
  echo ""
  echo "| | |"
  echo "|---|---|"
  echo "| From | \`$REPLACED\` |"
  echo "| To | \`$VERSION\` |"
  echo "| Image | \`${IMAGE##*@}\` (existing image, not rebuilt) |"
  echo "| Target (mock) | Container App \`$app\` in \`$rg\` |"
  echo ""
  echo "_Nothing was sent to Azure. The record is attached as an artifact._"
} >> "$SUMMARY"
