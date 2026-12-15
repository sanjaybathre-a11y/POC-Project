#!/usr/bin/env bash
# Writes the record of the versioned artifact that CI #2 published, so it shows up in the run's
# "Artifacts" list and at the top of the run summary. The image itself lives in the container
# registry (GitHub Packages), which an Actions run does not list, so this file is the visible receipt.
#
# Usage: write-version-manifest.sh <version> <image-without-tag> <digest> [output-dir]
# Writes: <output-dir>/artifact-<version>.json  (default output-dir: version-record)
set -euo pipefail

VERSION="${1:?version required, for example 1.0.9}"
IMAGE="${2:?image name required, for example ghcr.io/owner/repo}"
DIGEST="${3:?image digest required, for example sha256:abc...}"
OUT_DIR="${4:-version-record}"
SUMMARY="${GITHUB_STEP_SUMMARY:-/dev/null}"

commit="${GITHUB_SHA:-local}"
short="${commit:0:7}"
repo="${GITHUB_REPOSITORY:-owner/repo}"
repo_name="${repo##*/}"
run_url="${GITHUB_SERVER_URL:-https://github.com}/${repo}/actions/runs/${GITHUB_RUN_ID:-0}"
package_url="${GITHUB_SERVER_URL:-https://github.com}/${repo}/pkgs/container/${repo_name,,}"
by_digest="${IMAGE}@${DIGEST}"

mkdir -p "$OUT_DIR"
file="$OUT_DIR/artifact-${VERSION}.json"

jq -n \
  --arg version "$VERSION" --arg commit "$commit" --arg short "$short" --arg image "$IMAGE" \
  --arg digest "$DIGEST" --arg ref "$by_digest" --arg run "$run_url" --arg pkg "$package_url" \
  --arg actor "${GITHUB_ACTOR:-local}" --arg at "$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
  '{
    version: $version,
    commit: $commit,
    image: $image,
    digest: $digest,
    reference: $ref,
    tags: [$version, ("sha-" + $short)],
    built_once: true,
    note: "Built once in CI #2. This exact image, identified by its digest, is promoted through DEV, QA, STAGING and PROD.",
    pull_by_version: ("docker pull " + $image + ":" + $version),
    pull_by_digest: ("docker pull " + $ref),
    package_page: $pkg,
    pipeline_run: $run,
    published_by: $actor,
    published_at: $at
  }' > "$file"

{
  echo "## Versioned artifact published: \`${VERSION}\`"
  echo ""
  echo "| | |"
  echo "|---|---|"
  echo "| Version | \`${VERSION}\` |"
  echo "| Commit | \`${short}\` |"
  echo "| Image | \`${IMAGE}:${VERSION}\` |"
  echo "| Digest | \`${DIGEST}\` |"
  echo ""
  echo '```'
  echo "docker pull ${IMAGE}:${VERSION}"
  echo '```'
  echo "Package page: ${package_url}"
  echo ""
  echo "The same record is attached to this run as the \`versioned-artifact-${VERSION}\` artifact. This exact image is promoted through every environment."
} >> "$SUMMARY"

echo "Wrote $file"
