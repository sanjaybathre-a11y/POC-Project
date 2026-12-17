# AI review (advisory)

An AI reviewer (Claude) comments on every pull request into `develop`, **before** the human reviewers (slide 7, step 6).

| | |
|---|---|
| Workflow | `.github/workflows/ai-review.yml` (job **AI review (advisory)**) |
| Can approve or block a merge? | **No.** It is not a required check. Humans approve; the required checks decide. |
| Runs on | PRs into `develop` that are not drafts, not from Dependabot, not from forks, and change more than docs |
| Review format | One short comment: a verdict line, then at most 5 findings, each with **what**, **Why**, **Impact**, **Fix** |
| Permissions | `contents: read`, `pull-requests: write`, `issues: write`, `id-token: write` |

## How it differs from the Security tab scans

| | AI review | CodeQL (and Dependabot, secret scanning) |
|---|---|---|
| What it is | An AI reads this PR's changes and gives its opinion | Rule-based scanners that match known vulnerability patterns |
| Where results appear | One comment on the pull request | Security and quality tab (Code scanning, Dependabot, Secret scanning) and the PR checks |
| Repeatable? | Mostly, but wording and findings can vary between runs | Yes, same code gives the same alerts |
| Can block a merge? | No | CodeQL can fail its check; the package scan is a required check |

A finding labelled "Security" in the AI review is the AI's judgment. It will not appear in the Security tab unless CodeQL also detects it. Every AI review comment says so in its 🔎 scan-type line.

## Turn it on

1. Install the Claude GitHub app on the repository (repository admin).
2. Add the repository secret `ANTHROPIC_API_KEY` (Settings, Secrets and variables, Actions).
3. Open or update a pull request. The review appears as one comment, updated on each push.

## AI gateway

The token comes from the team's AI gateway, so Claude Code is pointed at it with `ANTHROPIC_BASE_URL` (default `https://gateway.creatingwow.in`) and sends the token as `ANTHROPIC_AUTH_TOKEN`. The repository secret is still called `ANTHROPIC_API_KEY` and holds the gateway token. Allowed models: `claude-sonnet-5-5` (review) and `claude-haiku-5-5` (background calls).
Two optional repository variables (Settings, Secrets and variables, Actions, **Variables** tab) change the defaults without editing code:

| Variable | Default | Use |
|---|---|---|
| `ANTHROPIC_BASE_URL` | `https://gateway.creatingwow.in` | Gateway address |
| `AI_REVIEW_MODEL` | `claude-sonnet-5-5` | Model name; must be one the gateway allows |

## Mock mode (no key yet)

With no `ANTHROPIC_API_KEY` secret the workflow uses a fake default (`mock-anthropic-api-key-not-real`), reviews nothing, and posts one placeholder comment that shows the format. This mirrors the mocked Key Vault and Azure parts.

## Notes

- The Claude app checks that the workflow file on the default branch (`main`) matches the pull request's copy. `main` receives this file when the first pipeline run after the merge promotes `develop`, so live reviews start after that.
- **One comment only.** The reviewer posts a fresh comment on every run, so `scripts/ai-review-dedupe.sh` runs afterwards and deletes the older ones (and the mock-mode placeholder). The newest review stays.
- Treat AI comments as suggestions. A wrong or noisy comment can be ignored.
- The model reads the diff only, and nothing is sent anywhere else.
