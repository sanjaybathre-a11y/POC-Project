# POC-Project: CI/CD proof of concept

A small **.NET 10 Blazor** app (a task list) whose real purpose is to prove the CI/CD flow proposed on
slide 7 of the *CI/CD Modernization: Recommended sequence* deck: **feature branches into `develop`,
tested on `develop`, then promoted to `main` with no rebuild**, using **GitHub Actions**.

> The app is intentionally trivial. Everything interesting is in `.github/`, `scripts/` and the branching rules below.

[![CI 1 - Pull request](https://github.com/sanjaybathre-a11y/POC-Project/actions/workflows/ci-1-pull-request.yml/badge.svg?branch=develop)](https://github.com/sanjaybathre-a11y/POC-Project/actions/workflows/ci-1-pull-request.yml)
[![CI 2 + CD](https://github.com/sanjaybathre-a11y/POC-Project/actions/workflows/ci-2-cd-develop.yml/badge.svg?branch=develop)](https://github.com/sanjaybathre-a11y/POC-Project/actions/workflows/ci-2-cd-develop.yml)
[![CodeQL](https://github.com/sanjaybathre-a11y/POC-Project/actions/workflows/codeql.yml/badge.svg?branch=develop)](https://github.com/sanjaybathre-a11y/POC-Project/actions/workflows/codeql.yml)

## The flow at a glance

```mermaid
flowchart LR
    A["feature or bugfix branch"] -->|"pull request"| B["CI 1<br/>build, tests, coverage,<br/>security scans"]
    B -->|"review + merge"| C["develop"]
    C --> D["CI 2<br/>full tests, ONE image,<br/>image scan, SBOM"]
    D --> E["DEV<br/>smoke tests"]
    E --> F["QA<br/>integration tests"]
    F -->|"QA lead sign-off"| G["STAGING<br/>final checks"]
    G -->|"release manager sign-off"| H["main + GitHub Release<br/>no rebuild"]
    H --> I["PROD<br/>health checks"]
    I -.->|"problem"| J["Rollback<br/>redeploy earlier image"]
```

Security and the Azure mock: [SECURITY.md](SECURITY.md), [docs/MOCK-AZURE.md](docs/MOCK-AZURE.md). Presenting it: [docs/DEMO-RUNBOOK.md](docs/DEMO-RUNBOOK.md). What comes next: [docs/ROADMAP.md](docs/ROADMAP.md).

## Branching strategy (slide 7, option B)

```
feature/101-add-thing ──PR──▶ develop ──promote (fast-forward, same commit)──▶ main
        ▲                        │
        └── branch from latest   └── CI #2 → DEV → QA → STAGING → PROD
```

| Rule | Detail |
|---|---|
| Long-lived branches | `develop` (integration, tested here) and `main` (only tested, signed-off work) |
| Work branches | `feature/<work-item>-short-desc`; also `bugfix/…` and `hotfix/…` |
| Start from | the latest `develop`, one branch per work item |
| Lifetime and size | days, not weeks; small PRs (aim under 400 changed lines) |
| Merge | pull request into `develop`, **squash merge**, branch deleted afterwards |
| Promotion | `develop` → `main` by **fast-forward of the tested commit**, after sign-off; nothing is rebuilt |
| Direct pushes | not allowed on `develop` or `main` |
| Unfinished work | hide behind feature flags |

## How the 11 steps map to this repo

| # | Slide 7 step | Where it happens |
|---|---|---|
| 1 | Branch from develop | You: `git switch -c feature/101-short-desc develop` |
| 2 | Code + unit tests, run locally | `dotnet test --filter "Category=Unit"` |
| 3 | Commit and push | You: small, focused commits |
| 4 | Raise PR `feature → develop` | GitHub (template in `.github/pull_request_template.md`) |
| 5 | **CI #1** on the PR: build, unit tests with coverage, quality + security scans | `ci-1-pull-request.yml`, `codeql.yml` |
| 6 | Peer review once CI is green | `CODEOWNERS` + branch policy |
| 7 | Rework loop: fix, push, CI #1 re-runs | Automatic on every push to the PR |
| 8 | Approvals and policies, merge to develop | Branch policy on `develop` |
| 9 | **CI #2** on develop: build, full test suite, versioned artifact, publish | `ci-2-cd-develop.yml` job *CI 2*: image `ghcr.io/<owner>/<repo>:1.0.<run>` |
| 10 | **CD**: DEV (smoke) → QA (integration) → **QA lead sign-off** → STAGING (final checks, UAT) | jobs `cd-dev`, `cd-qa`, `cd-staging` |
| 11 | **Release manager sign-off** → merge to main (no rebuild) → PROD health checks, monitor | job `cd-production`: fast-forwards `main`, health-checks PROD, then publishes the GitHub Release `v1.0.<run>`; rollback via the `Rollback` workflow (Azure part mocked) |

**Build once, deploy many:** CI #2 builds the container image once. Every CD stage pulls that same image **by digest** and
only sets `DEPLOY_ENVIRONMENT`. The home page and `GET /api/version` show version, commit and environment, and every
stage's script asserts the version it expects, so promotion of one artifact is visible and checked.

### Pipeline checks

| Stage | Blocks on |
|---|---|
| CI #1 | branch name convention, build, unit tests, **line coverage ≥ 80 %** on `CicdPoc.Core`, no vulnerable NuGet packages. Advisory: code style, PR size. |
| CI #2 | build, **full** suite (unit + in-memory integration tests), **image scan (Trivy): no CRITICAL findings that have a fix**. Also produces a CycloneDX SBOM and build provenance. |
| DEV | `scripts/smoke-test.sh` (includes: secrets were injected, not placeholders) |
| QA / STAGING | `scripts/integration-test.sh` |
| PROD | `scripts/health-check.sh` (read-only) |

Which checks should block a merge is still an open question in the deck (Decision 3). The coverage threshold is the
`MIN_COVERAGE` env var in `ci-1-pull-request.yml`, and code style is `continue-on-error` for now.

## Repository layout

```
src/CicdPoc.Core/      task logic + BuildInfo (plain class library)
src/CicdPoc.Web/       Blazor Web App (interactive server): Home, Tasks, Counter; /health, /api/version, /api/tasks
tests/CicdPoc.Tests/   xUnit: Unit/ (CI #1 + CI #2) and Integration/ (CI #2 only, in-memory web app)
scripts/               smoke / integration / health checks, and setup-repo.sh
docs/CONFIGURATION.md  secrets and settings: Azure Key Vault, OIDC, the settings template
docs/                  also: MOCK-AZURE.md, DEMO-RUNBOOK.md, ROADMAP.md
SECURITY.md            vulnerability reporting and the security controls
.github/dependabot.yml weekly dependency updates, targeting develop
.github/workflows/     ci-1-pull-request.yml, ci-2-cd-develop.yml, codeql.yml
.github/actions/       deploy-and-check (deploy + check) and load-secrets (Azure Key Vault -> env vars)
Dockerfile             the one image that is promoted through every environment
```

## Configuration and secrets

The app needs a **Postgres connection string** and an **Okta client id/secret**. None of these are in the repository or the image:

- `appsettings.json` is a **template** with placeholders such as `__OKTA_CLIENT_SECRET__`.
- The real values live in **Azure Key Vault** (one vault per environment).
- Each CD stage reads them (OIDC login, no stored credentials) and injects them as environment variables, which override the template.
- `appsettings.Development.json` holds **dummy** values for local runs only, and is excluded from the image.
- `GET /api/config/status` returns only `true/false` per secret group; every CD stage asserts it.

Full setup, secret names and the Azure steps: [docs/CONFIGURATION.md](docs/CONFIGURATION.md).

## Run locally

Requires the .NET 10 SDK.

```bash
dotnet run --project src/CicdPoc.Web          # http://localhost:5192
dotnet test                                   # everything
dotnet test --filter "Category=Unit"          # what CI #1 runs
docker build -t poc --build-arg VERSION=1.0.0 --build-arg COMMIT=local . && docker run -p 8080:8080 poc
```

## One-time repository setup

1. Push `main` and `develop` (the initial commit is the only one allowed straight onto `main`, because no pipeline exists yet).
2. As a repo admin, with the GitHub CLI logged in:
   ```bash
   ./scripts/setup-repo.sh <owner>/POC-Project <qa-lead-username> <release-manager-username>
   ```
   This applies the branch policies, squash-only merging, and creates the `dev`, `qa`, `staging` and `production` environments with
   **required reviewers on `staging` (QA lead) and `production` (release manager)**.
3. Add a repository secret **`PROMOTE_TOKEN`**: a fine-grained personal access token of an admin with *Contents: read and write*.
   The production job uses it to fast-forward the protected `main` branch. (Without it the job falls back to `GITHUB_TOKEN`, which a protected `main` will reject.)
4. Environment required-reviewers and `CodeQL` on private repos need a public repository or a paid GitHub plan. On a free private repo, the
   sign-off gates and CodeQL will not work; the rest of the flow does.

## Demo: walk one change through the whole flow

```bash
git switch develop && git pull
git switch -c feature/102-your-change
# edit, add a unit test, then:
dotnet test --filter "Category=Unit"
git commit -am "Your change" && git push -u origin feature/102-your-change
gh pr create --base develop --fill
```

Then: CI #1 turns green → review and **squash merge** → *CI 2 + CD - develop* starts → approve **staging** (QA lead) → approve **production**
(release manager) → `main` now points at the same commit that was tested, and a GitHub Release `v1.0.<run>` is published.
The full presenter script is [docs/DEMO-RUNBOOK.md](docs/DEMO-RUNBOOK.md).

## What is mocked

Only the Azure parts, each behind one switch: the **Key Vault** (dummy values in `deploy/mock-azure/`) and the **Azure deployment and rollback**
(`scripts/mock-azure-deploy.sh` and `scripts/mock-azure-rollback.sh` print and record what the real commands would do). Everything else is real:
the PR flow, CI, the image, promotion by digest, the checks against the running container, the merge to `main`, the release, and finding and
pulling the earlier image for a rollback.
Details and the switch-over steps: [docs/MOCK-AZURE.md](docs/MOCK-AZURE.md).

- **Not included yet:** the optional AI review step (Decision 4), the DB refresh, monitoring, and a quality gate such as SonarCloud ([docs/ROADMAP.md](docs/ROADMAP.md)).
- The task list is in memory and shared by all visitors; it resets on restart.
