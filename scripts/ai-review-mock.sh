#!/usr/bin/env bash
# Posts (or updates) ONE placeholder comment on a pull request when no Anthropic API key is configured.
# Usage: ai-review-mock.sh <owner/repo> <pr-number>
# Needs: gh, with GH_TOKEN allowed to write pull-request comments.
#
# It reviews nothing. It only tells the reader the AI reviewer is in mock mode and shows the format
# the real review will use, so the demo works without a key.
set -euo pipefail

REPO="${1:?usage: ai-review-mock.sh <owner/repo> <pr-number>}"
PR="${2:?pull request number required}"
MARKER="<!-- ai-review-bot -->"

body="$(cat <<BODY
${MARKER}
## 🤖 AI Review · Advisory
**Mock mode: nothing was reviewed** · no \`ANTHROPIC_API_KEY\` is configured
🔎 *Scan type: AI review of this pull request's changes. It is not a CodeQL scan, so findings are not listed in the Security tab. CodeQL, dependency and secret scan results are reported separately under [Security and quality](https://github.com/${REPO}/security).*

---

Add the key as a repository secret and this comment is replaced by a short review in this layout (example only):

#### 🟠 Medium · Bug
**\`src/Example.cs:42\`**: what is wrong, in one short sentence
- **Why:** the reason it is a problem.
- **Impact:** what can go wrong, and for whom.
- **Fix:** one-line suggestion.

---
<sub>Advisory only: it does not approve or block a merge. Human approvals and the required checks decide.</sub>
BODY
)"

existing="$(gh api "repos/${REPO}/issues/${PR}/comments?per_page=100" \
  --jq "[.[] | select(.body | contains(\"${MARKER}\"))][0].id // empty")"

if [ -n "$existing" ]; then
  gh api -X PATCH "repos/${REPO}/issues/comments/${existing}" -f body="$body" >/dev/null
  echo "Updated the mock AI review comment (${existing})."
else
  gh api -X POST "repos/${REPO}/issues/${PR}/comments" -f body="$body" >/dev/null
  echo "Posted the mock AI review comment."
fi
