#!/usr/bin/env bash
# SECURITY DEMO ONLY. Shows GitHub push protection (secret scanning) live.
#
# What it does: makes a throwaway branch from develop, adds ONE file that holds
# made-up, random, secret-looking values, commits it and pushes it.
# Push protection is expected to BLOCK the push. That block is the demo.
#
# The values are generated on your machine when you run this script and are
# never stored in the repository. None of them is a real credential.
set -euo pipefail

BRANCH="${1:-feature/114-secret-scan-demo}"
rand() { LC_ALL=C tr -dc "$1" </dev/urandom | head -c "$2"; }

git fetch origin develop
git switch -c "$BRANCH" origin/develop

mkdir -p config
{
  echo "# DEMO ONLY: made-up values, not real credentials"
  echo "STRIPE_API_KEY=sk_live_$(rand 'A-Za-z0-9' 24)"
  echo "SLACK_BOT_TOKEN=xoxb-$(rand '0-9' 12)-$(rand '0-9' 13)-$(rand 'A-Za-z0-9' 24)"
} > config/demo-leaked.env

git add config/demo-leaked.env
git commit -m "Demo: add a file with secret-looking values (push protection should block this)"

echo
echo "Pushing now. Expected result: the push is BLOCKED by GitHub push protection."
git push -u origin "$BRANCH" || echo "Push blocked or failed. If it says GH013 'Push cannot contain secrets', the demo worked."
