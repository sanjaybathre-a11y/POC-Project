#!/usr/bin/env bash
# Integration checks against a deployed instance (QA and STAGING stages).
# Usage: integration-test.sh <base-url> <expected-version> [expected-environment]
set -euo pipefail

BASE_URL="${1:?base url required}"
EXPECTED_VERSION="${2:?expected version required}"
EXPECTED_ENV="${3:-}"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

fail() { echo "INTEGRATION FAIL: $*" >&2; exit 1; }

# Everything the smoke test checks, plus functional behaviour.
"$HERE/smoke-test.sh" "$BASE_URL" "$EXPECTED_VERSION" "$EXPECTED_ENV"

echo "== GET $BASE_URL/ (home page shows this build)"
home="$(curl -fsS --max-time 10 "$BASE_URL/")" || fail "home page unreachable"
echo "$home" | grep -q "CI/CD POC" || fail "home page missing title"
echo "$home" | grep -q "$EXPECTED_VERSION" || fail "home page does not show version $EXPECTED_VERSION"

echo "== GET $BASE_URL/tasks"
curl -fsS --max-time 10 -o /dev/null "$BASE_URL/tasks" || fail "/tasks page unreachable"

echo "== POST $BASE_URL/api/tasks"
title="integration-$(date +%s)"
status="$(curl -sS --max-time 10 -o /dev/null -w '%{http_code}' \
  -H 'Content-Type: application/json' -d "{\"title\":\"$title\"}" "$BASE_URL/api/tasks")"
[ "$status" = "201" ] || fail "POST /api/tasks returned $status, expected 201"

curl -fsS --max-time 10 "$BASE_URL/api/tasks" | jq -e --arg t "$title" 'any(.[]; .title == $t)' >/dev/null \
  || fail "created task not found in GET /api/tasks"

echo "== POST $BASE_URL/api/tasks (empty title must be rejected)"
status="$(curl -sS --max-time 10 -o /dev/null -w '%{http_code}' \
  -H 'Content-Type: application/json' -d '{"title":"  "}' "$BASE_URL/api/tasks")"
[ "$status" = "400" ] || fail "empty title returned $status, expected 400"

echo "INTEGRATION OK"
