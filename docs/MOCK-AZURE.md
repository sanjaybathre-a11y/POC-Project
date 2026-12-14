# What is mocked until Azure is available

The pipeline is real. Only the two Azure pieces are mocked, so the demo runs without an Azure subscription.
Each mock sits behind one switch and is replaced without redesigning anything.

## Real vs mocked

| Part | Status | Detail |
|---|---|---|
| Branching, PRs, reviews, rulesets | **Real** | GitHub |
| CI #1 (PR) and CI #2 (develop): build, tests, coverage, scans | **Real** | GitHub Actions |
| Versioned container image in a registry | **Real** | GHCR, built once |
| Promotion of one image by digest through DEV, QA, STAGING, PROD | **Real** | same digest in every stage |
| Smoke, integration and health checks against the running app | **Real** | the actual container is started and called |
| Merge `develop` to `main` (no rebuild) and GitHub Release | **Real** | after PROD is healthy |
| Rollback: finding the earlier release, pulling its existing image, health checks | **Real** | `Rollback` workflow |
| **Azure Key Vault** | **Mocked** | JSON files in `deploy/mock-azure/`, one per environment |
| **Azure deployment** (Container Apps) and **database migration** | **Mocked** | `scripts/mock-azure-deploy.sh` prints the `az` commands and writes a manifest; nothing is sent to Azure |
| **Azure rollback** (re-pointing the app at the earlier image) | **Mocked** | `scripts/mock-azure-rollback.sh` prints the `az` commands and writes a rollback record; nothing is sent to Azure |
| Environment URLs | **None** | the app runs on the CI runner for the checks, then is stopped |

## How the mocks work

**Mock Key Vault.** `deploy/mock-azure/keyvault-<env>.json` holds dummy secrets under the *same names* a real vault uses
(`ConnectionStrings--Postgres`, `Okta--Domain`, `Okta--ClientId`, `Okta--ClientSecret`). `scripts/load-secrets.sh` reads them with the
same loop, masking and injection as it would use for a real vault. When `KEYVAULT_NAME` is set on a GitHub Environment, the very same
script reads from Azure instead. Only the "fetch a value" line differs. CI #1 checks that all four mock vaults are complete.

**Mock deployment.** For every stage, `scripts/mock-azure-deploy.sh` prints what a real Azure Container Apps deployment would do
(`az containerapp update ...`, a database migration step) and writes `deployment-<env>.json`: the release, the image digest, the app settings
as **Key Vault references** (never values), the vault and database names. It is attached to the run as an artifact and summarised on the run page.
The app is then really started from the same image so the checks are genuine.

**Mock rollback.** The `Rollback` workflow works out the version to go back to (by default the release before the latest one), checks that its
image still exists in the registry, then `scripts/mock-azure-rollback.sh` prints what a real rollback would do and writes `rollback-<env>.json`
(from-version, to-version, image digest, `rebuilt: false`). The app is really started from that earlier image and the health checks run.

Every value in `deploy/mock-azure/` is a dummy, labelled `mock` / `not-real`. They are not credentials for anything.

## The two switches

| Variable (GitHub Environment or repository) | Unset or default | When Azure is ready |
|---|---|---|
| `KEYVAULT_NAME` (+ `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`) | mock Key Vault | the real vault is used. Setup: [CONFIGURATION.md](CONFIGURATION.md) |
| `DEPLOY_TARGET` | `mock` | `azure`, after the deploy step below is written |

Setting `DEPLOY_TARGET=azure` today fails on purpose with a clear message, so the mock can never be mistaken for a real deploy.

## Switching over when you get an Azure subscription

1. **Key Vaults (no code change).** Create one vault per environment, add the four secrets, create the OIDC identity and set the four
   variables on each GitHub Environment. Follow [CONFIGURATION.md](CONFIGURATION.md). The next run reads real secrets.
2. **Hosting.** Create per environment: a resource group, a Container Apps environment and app (names used by the mock:
   `rg-poc-<env>`, `ca-poc-<env>`), a managed identity with *Key Vault Secrets User* on that environment's vault, and an
   Azure Database for PostgreSQL flexible server (`pg-poc-<env>`).
3. **Real deploy and rollback step.** In `.github/actions/deploy-and-check/action.yml`, replace the "Mock Azure deployment" and "Mock Azure rollback"
   steps with `azure/login` and `az containerapp update --image <image@digest> ...`, using Key Vault references for the secrets, and add the real
   database migration. (A rollback is the same command with the earlier image.)
   Keep the checks that follow: point them at the app's real URL instead of `localhost:8080`.
4. **Flip the switch.** Set the `DEPLOY_TARGET` variable to `azure`, and set `require-keyvault: true` on the PROD `load-secrets` step so PROD can
   never fall back to the mock vault.
5. **Registry.** GHCR works from Container Apps with a pull credential. Or push the same image to Azure Container Registry in CI #2.
6. **Remove `deploy/mock-azure/`** and the mock script once nothing uses them.

Items 1 and 4 are configuration. Items 2, 3 and 5 are the real work, and the manifest the mock already writes is the checklist of what
each environment needs.
