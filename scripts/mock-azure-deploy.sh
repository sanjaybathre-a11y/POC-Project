#!/usr/bin/env bash
# MOCK of the Azure deployment step. It does NOT call Azure.
# It prints what a real deploy to Azure Container Apps would do, and writes a deployment manifest
# (what would be deployed, with Key Vault REFERENCES instead of secret values).
#
# Usage: mock-azure-deploy.sh <environment-name: DEV|QA|STAGING|PROD> <image@digest> <version> [output-dir]
# Writes: <output-dir>/deployment-<env>.json (default output-dir: $RUNNER_TEMP/mock-azure or /tmp/mock-azure)
set -euo pipefail

ENV_NAME="${1:?environment name required (DEV, QA, STAGING, PROD)}"
IMAGE="${2:?image reference required}"
VERSION="${3:?version required}"
OUT_DIR="${4:-${RUNNER_TEMP:-/tmp}/mock-azure}"
SUMMARY="${GITHUB_STEP_SUMMARY:-/dev/null}"

env_lc="$(echo "$ENV_NAME" | tr '[:upper:]' '[:lower:]')"
rg="rg-poc-$env_lc"
app="ca-poc-$env_lc"
vault="kv-poc-$env_lc"
pg="pg-poc-$env_lc"
commit="${GITHUB_SHA:-local}"
actor="${GITHUB_ACTOR:-local}"
run_url="${GITHUB_SERVER_URL:-https://github.com}/${GITHUB_REPOSITORY:-owner/repo}/actions/runs/${GITHUB_RUN_ID:-0}"

kv_ref() {  # <secret name> -> App Service / Container Apps style Key Vault reference
  echo "@Microsoft.KeyVault(SecretUri=https://$vault.vault.azure.net/secrets/$1/)"
}

mkdir -p "$OUT_DIR"
manifest="$OUT_DIR/deployment-$env_lc.json"

jq -n \
  --arg env "$ENV_NAME" --arg rg "$rg" --arg app "$app" --arg vault "$vault" --arg pg "$pg" \
  --arg image "$IMAGE" --arg version "$VERSION" --arg commit "$commit" \
  --arg actor "$actor" --arg run "$run_url" --arg at "$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
  --arg pgref "$(kv_ref ConnectionStrings--Postgres)" \
  --arg odom "$(kv_ref Okta--Domain)" --arg oid "$(kv_ref Okta--ClientId)" --arg osec "$(kv_ref Okta--ClientSecret)" \
  '{
    mock: true,
    note: "MOCK: nothing was sent to Azure. This is what a real deployment would apply.",
    environment: $env,
    target: { type: "Azure Container Apps", resourceGroup: $rg, containerApp: $app },
    release: { version: $version, image: $image, commit: $commit },
    appSettings: {
      DEPLOY_ENVIRONMENT: $env,
      ConnectionStrings__Postgres: $pgref,
      Okta__Domain: $odom,
      Okta__ClientId: $oid,
      Okta__ClientSecret: $osec
    },
    secretsStore: { type: "Azure Key Vault", name: $vault, access: "managed identity, role Key Vault Secrets User" },
    database: { server: $pg, migrations: "mock: 0 pending" },
    deployedBy: $actor,
    deployedAt: $at,
    workflowRun: $run
  }' > "$manifest"

echo "[MOCK AZURE] Deploying release $VERSION to $ENV_NAME"
echo "[MOCK AZURE] az containerapp update --name $app --resource-group $rg --image $IMAGE \\"
echo "[MOCK AZURE]     --set-env-vars DEPLOY_ENVIRONMENT=$ENV_NAME ConnectionStrings__Postgres=secretref:postgres \\"
echo "[MOCK AZURE]     Okta__Domain=secretref:okta-domain Okta__ClientId=secretref:okta-client-id Okta__ClientSecret=secretref:okta-client-secret"
echo "[MOCK AZURE] Secrets are Key Vault references into '$vault'; no secret value is in the manifest or the image"
echo "[MOCK AZURE] Database $pg: applying migrations ... 0 pending (mock)"
echo "[MOCK AZURE] Manifest written to $manifest"

{
  echo "### Mock Azure deployment: $ENV_NAME"
  echo ""
  echo "| | |"
  echo "|---|---|"
  echo "| Release | \`$VERSION\` |"
  echo "| Image | \`${IMAGE##*@}\` |"
  echo "| Target (mock) | Container App \`$app\` in \`$rg\` |"
  echo "| Secrets | Key Vault \`$vault\` (references only) |"
  echo "| Database | \`$pg\`, 0 pending migrations (mock) |"
  echo ""
  echo "_Nothing was sent to Azure. The manifest is attached as an artifact._"
} >> "$SUMMARY"

