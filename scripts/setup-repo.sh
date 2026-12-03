#!/usr/bin/env bash
# One-time repository setup for the branching strategy and sign-offs on slide 7.
# Run by a repository ADMIN, after the first push of main and develop, with the GitHub CLI logged in.
#
# Usage: setup-repo.sh <owner/repo> [qa-lead-username] [release-manager-username]
#
# Applies:
#   - squash merge only, head branches deleted after merge
#   - develop: no direct pushes; PR + CODEOWNER review + CI #1 checks must pass
#   - main:    no direct pushes, no force pushes; only the promotion from develop updates it
#   - environments dev, qa, staging, production, with required reviewers on staging (QA lead)
#     and production (release manager)
set -euo pipefail

REPO="${1:?usage: setup-repo.sh <owner/repo> [qa-lead] [release-manager]}"
OWNER="${REPO%%/*}"
QA_LEAD="${2:-$OWNER}"
RELEASE_MANAGER="${3:-$OWNER}"
APPROVALS="${APPROVALS:-1}"   # the deck proposes 2 including a code owner; 1 is practical for a solo POC

echo "== Repository merge settings"
gh api -X PATCH "repos/$REPO" \
  -F allow_squash_merge=true -F allow_merge_commit=false -F allow_rebase_merge=false \
  -F delete_branch_on_merge=true >/dev/null

echo "== Branch policy: develop"
gh api -X PUT "repos/$REPO/branches/develop/protection" --input - >/dev/null <<EOF
{
  "required_status_checks": {
    "strict": true,
    "contexts": ["PR hygiene", "Build and unit tests", "Quality and security scans"]
  },
  "enforce_admins": false,
  "required_pull_request_reviews": {
    "required_approving_review_count": $APPROVALS,
    "require_code_owner_reviews": true,
    "dismiss_stale_reviews": true
  },
  "restrictions": null,
  "required_linear_history": true,
  "allow_force_pushes": false,
  "allow_deletions": false
}
EOF

echo "== Branch policy: main"
# enforce_admins=false lets the promotion job (using an admin's PROMOTE_TOKEN) fast-forward main,
# while everyone else must go through develop.
gh api -X PUT "repos/$REPO/branches/main/protection" --input - >/dev/null <<EOF
{
  "required_status_checks": null,
  "enforce_admins": false,
  "required_pull_request_reviews": {
    "required_approving_review_count": 1
  },
  "restrictions": null,
  "allow_force_pushes": false,
  "allow_deletions": false
}
EOF

env_with_reviewer() {  # <environment> <username or empty>
  local env="$1" user="$2"
  if [ -z "$user" ]; then
    gh api -X PUT "repos/$REPO/environments/$env" >/dev/null
    return
  fi
  local id
  id="$(gh api "users/$user" --jq .id)"
  gh api -X PUT "repos/$REPO/environments/$env" --input - >/dev/null <<EOF
{ "reviewers": [ { "type": "User", "id": $id } ] }
EOF
}

echo "== Environments"
env_with_reviewer dev ""
env_with_reviewer qa ""
env_with_reviewer staging "$QA_LEAD"               || echo "WARN: could not set reviewers on staging (needs a public repo or a paid plan)"
env_with_reviewer production "$RELEASE_MANAGER"    || echo "WARN: could not set reviewers on production (needs a public repo or a paid plan)"

cat <<'NOTE'

Done. Still manual:
  1. Add a repository secret PROMOTE_TOKEN (fine-grained PAT of an admin, Contents: read and write)
     so the production job can fast-forward the protected main branch.
  2. Settings > Actions > General: allow GitHub Actions to create and approve nothing extra; the defaults are fine.
NOTE
