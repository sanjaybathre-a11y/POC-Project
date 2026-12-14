#!/usr/bin/env bash
# Post-deploy health check (PROD stage). Read-only: it never creates data in production.
# Usage: health-check.sh <base-url> <expected-version> [expected-environment]
set -euo pipefail

BASE_URL="${1:?base url required}"
EXPECTED_VERSION="${2:?expected version required}"
EXPECTED_ENV="${3:-}"

fail() { echo "HEALTH FAIL: $*" >&2; exit 1; }

# Three consecutive healthy responses, one every 2 seconds.
for i in 1 2 3; do
  health="$(curl -fsS --max-time 10 "$BASE_URL/health")" || fail "/health unreachable (check $i)"
  [ "$health" = "Healthy" ] || fail "/health returned '$health' (check $i)"
  sleep 2
done

version_json="$(curl -fsS --max-time 10 "$BASE_URL/api/version")" || fail "/api/version unreachable"
echo "$version_json"
[ "$(echo "$version_json" | jq -r '.version')" = "$EXPECTED_VERSION" ] || fail "unexpected version"
if [ -n "$EXPECTED_ENV" ]; then
  [ "$(echo "$version_json" | jq -r '.environment')" = "$EXPECTED_ENV" ] || fail "unexpected environment"
fi

config_json="$(curl -fsS --max-time 10 "$BASE_URL/api/config/status")" || fail "/api/config/status unreachable"
echo "$config_json"
[ "$(echo "$config_json" | jq -r '.postgresConfigured')" = "true" ] || fail "Postgres connection string was not injected"
[ "$(echo "$config_json" | jq -r '.oktaConfigured')" = "true" ] || fail "Okta settings were not injected"

echo "HEALTH OK"
