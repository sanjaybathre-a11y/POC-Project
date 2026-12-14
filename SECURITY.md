# Security policy

## Reporting a vulnerability

Please **do not open a public issue** for a security problem. Report it privately through this repository's
**Security** tab: **Report a vulnerability** (private vulnerability reporting). Include what you found, how to reproduce it,
and the affected version. You will get an acknowledgement, and we will agree a fix and disclosure timeline with you.

## Supported versions

Only the latest release on `main` is supported. This repository is a proof of concept for a CI/CD pipeline.

## How the pipeline protects the code and the release

| Control | Where | When |
|---|---|---|
| Secret scanning and push protection | GitHub | every push; a recognised secret is blocked before it lands |
| Static code analysis (CodeQL) | `codeql.yml` | every PR to `develop`, every push to it, and weekly |
| Vulnerable NuGet packages | CI #1, blocking | every PR |
| Dependabot alerts, security updates and weekly version updates | GitHub and `.github/dependabot.yml` | continuous and weekly |
| Container image scan (Trivy), blocking on CRITICAL | CI #2 | every merge to `develop` |
| Software bill of materials (CycloneDX) and build provenance | CI #2 | every image |
| One image promoted by digest; no rebuild between environments | CI #2 and CD | every release |
| Secrets only in Azure Key Vault (mocked for now); none in the repo or the image | `load-secrets` action | every deploy |
| Rulesets: pull request, required checks, no force push or deletion (1 required approval is currently switched off for the POC) | GitHub | every change to `develop` |
| Environment approvals: QA lead for STAGING, release manager for PROD | GitHub Environments | every release |

## If a real secret is ever committed

Treat it as leaked. **Rotate it first** (in Azure Key Vault or the provider), then remove it from the repository history.
