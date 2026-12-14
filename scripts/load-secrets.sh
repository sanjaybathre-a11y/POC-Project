#!/usr/bin/env bash
# Loads the application's secrets into the CI job's environment as MASKED variables.
#
# Usage: load-secrets.sh <keyvault|mock> <vault-name | path-to-mock-vault.json>
#
#   keyvault  reads from a real Azure Key Vault (needs `az` logged in)
#   mock      reads from a JSON file in deploy/mock-azure/, laid out like a vault (names -> values)
#
# Both sources go through the same loop and the same naming rules, so switching from the mock to
# a real vault changes only WHERE a value is fetched from, not how it is injected.
#
# Key Vault secret names cannot contain ':' so '--' stands in for it; ASP.NET Core maps the
# environment variable form 'A__B' to the setting 'A:B'.
set -euo pipefail

SOURCE="${1:?usage: load-secrets.sh <keyvault|mock> <vault-name|mock-file>}"
TARGET="${2:?vault name or mock file required}"
: "${GITHUB_ENV:?GITHUB_ENV must point at the file that exports variables to later steps}"
SUMMARY="${GITHUB_STEP_SUMMARY:-/dev/null}"

case "$SOURCE" in
  keyvault) ;;
  mock)
    [ -f "$TARGET" ] || { echo "::error::Mock vault file not found: $TARGET"; exit 1; }
    ;;
  *) echo "::error::Unknown secrets source '$SOURCE' (expected keyvault or mock)"; exit 1 ;;
esac

fetch() {  # <secret name>
  case "$SOURCE" in
    keyvault) az keyvault secret show --vault-name "$TARGET" --name "$1" --query value -o tsv ;;
    mock)     jq -r --arg n "$1" '.secrets[$n] // empty' "$TARGET" ;;
  esac
}

load() {  # <key vault secret name> <environment variable name>
  local value
  value="$(fetch "$1")"
  if [ -z "$value" ]; then
    echo "::error::Secret '$1' is missing or empty ($SOURCE: $TARGET)"
    exit 1
  fi
  echo "::add-mask::$value"
  {
    echo "$2<<__SECRET_VALUE_EOF__"
    echo "$value"
    echo "__SECRET_VALUE_EOF__"
  } >> "$GITHUB_ENV"
}

load "ConnectionStrings--Postgres" "ConnectionStrings__Postgres"
load "Okta--Domain"                "Okta__Domain"
load "Okta--ClientId"              "Okta__ClientId"
load "Okta--ClientSecret"          "Okta__ClientSecret"

if [ "$SOURCE" = "mock" ]; then
  vault_label="$(jq -r '.vaultName' "$TARGET")"
  echo "::notice::Secrets loaded from the MOCK Key Vault '$vault_label'. Set KEYVAULT_NAME on this GitHub Environment to use a real vault."
  echo "Secrets source: **MOCK Key Vault** \`$vault_label\` (4 secrets, dummy values)" >> "$SUMMARY"
else
  echo "Loaded 4 secrets from Azure Key Vault '$TARGET'."
  echo "Secrets source: Azure Key Vault \`$TARGET\` (4 secrets)" >> "$SUMMARY"
fi
