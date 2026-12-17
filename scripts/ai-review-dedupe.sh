#!/usr/bin/env bash
# Keeps ONE AI review comment on a pull request.
# Usage: ai-review-dedupe.sh <owner/repo> <pr-number>
#
# The reviewer posts a new comment on every run, so older ones pile up. This keeps the newest comment written by
# claude[bot] and deletes the earlier ones, plus the mock-mode placeholder (marked with <!-- ai-review-bot -->).
# If there is no claude[bot] comment (for example the review failed), nothing is deleted.
set -euo pipefail

REPO="${1:?usage: ai-review-dedupe.sh <owner/repo> <pr-number>}"
PR="${2:?pull request number required}"
MARKER="<!-- ai-review-bot -->"

ids="$(gh api --paginate "repos/${REPO}/issues/${PR}/comments?per_page=100" --jq "
  . as \$all
  | [\$all[] | select(.user.login == \"claude[bot]\")] as \$reviews
  | if (\$reviews | length) == 0 then empty
    else ( [\$reviews[] | .id] | sort | .[:-1] ) + [\$all[] | select(.body | contains(\"${MARKER}\")) | .id] | unique | .[]
    end")"

if [ -z "$ids" ]; then
  echo "Nothing to remove."
  exit 0
fi

for id in $ids; do
  gh api -X DELETE "repos/${REPO}/issues/comments/${id}" >/dev/null
  echo "Removed older AI review comment ${id}."
done
