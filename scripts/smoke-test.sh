#!/usr/bin/env bash
# Smoke test (DEV stage): is the app up, and is it the build we expect?
# Usage: smoke-test.sh <base-url> <expected-version> [expected-environment]
set -euo pipefail

BASE_URL="${1:?base url required}"
EXPECTED_VERSION="${2:?expected version required}"
EXPECTED_ENV="${3:-}"

fail() { echo "SMOKE FAIL: $*" >&2; exit 1; }

echo "== GET $BASE_URL/health"
health="$(curl -fsS --max-time 10 "$BASE_URL/health")" || fail "/health unreachable"
[ "$health" = "Healthy" ] || fail "/health returned '$health'"

echo "== GET $BASE_URL/api/version"
version_json="$(curl -fsS --max-time 10 "$BASE_URL/api/version")" || fail "/api/version unreachable"
echo "$version_json"

actual_version="$(echo "$version_json" | jq -r '.version')"
[ "$actual_version" = "$EXPECTED_VERSION" ] || fail "version is '$actual_version', expected '$EXPECTED_VERSION'"

if [ -n "$EXPECTED_ENV" ]; then
  actual_env="$(echo "$version_json" | jq -r '.environment')"
  [ "$actual_env" = "$EXPECTED_ENV" ] || fail "environment is '$actual_env', expected '$EXPECTED_ENV'"
fi

echo "== GET $BASE_URL/api/config/status (secrets injected; values are never returned)"
config_json="$(curl -fsS --max-time 10 "$BASE_URL/api/config/status")" || fail "/api/config/status unreachable"
echo "$config_json"
[ "$(echo "$config_json" | jq -r '.postgresConfigured')" = "true" ] \
  || fail "Postgres connection string is still the template placeholder: the secret was not injected"
[ "$(echo "$config_json" | jq -r '.oktaConfigured')" = "true" ] \
  || fail "Okta settings are still template placeholders: the secrets were not injected"

echo "SMOKE OK"
