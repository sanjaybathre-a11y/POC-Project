# Configuration and secrets

**Rule: no real secret is ever committed or baked into the image.** Secrets live in **Azure Key Vault**.
The repository holds only a *template* of the settings; the pipeline fills in the real values at deploy time.

## How it fits together

```
 Azure Key Vault (one per environment)           GitHub Actions (CD stage)                 Running container
 ┌────────────────────────────────┐   OIDC    ┌───────────────────────────────┐  env vars  ┌──────────────────────┐
 │ ConnectionStrings--Postgres    │ ───────▶  │ load-secrets action           │ ─────────▶ │ ConnectionStrings__… │
 │ Okta--Domain                   │  (no      │  - az login via OIDC          │  (masked   │ Okta__Domain         │
 │ Okta--ClientId                 │  stored   │  - az keyvault secret show    │   in logs) │ Okta__ClientId       │
 │ Okta--ClientSecret             │  creds)   │  - mask + export as env vars  │            │ Okta__ClientSecret   │
 └────────────────────────────────┘           └───────────────────────────────┘            └──────────────────────┘
                                                                                      overrides the appsettings.json template
```

The container image is built **once** and is identical in DEV, QA, STAGING and PROD. Only the environment variables
injected at start-up differ, which is what keeps "build once, deploy many" true.

## The settings template

`src/CicdPoc.Web/appsettings.json` is a **template**. Every secret value is a placeholder of the form `__NAME__`:

| Setting | Template placeholder | Key Vault secret name | Environment variable |
|---|---|---|---|
| `ConnectionStrings:Postgres` | `Host=__POSTGRES_HOST__;Port=5432;Database=__POSTGRES_DATABASE__;Username=__POSTGRES_USER__;Password=__POSTGRES_PASSWORD__` | `ConnectionStrings--Postgres` | `ConnectionStrings__Postgres` |
| `Okta:Domain` | `__OKTA_DOMAIN__` | `Okta--Domain` | `Okta__Domain` |
| `Okta:ClientId` | `__OKTA_CLIENT_ID__` | `Okta--ClientId` | `Okta__ClientId` |
| `Okta:ClientSecret` | `__OKTA_CLIENT_SECRET__` | `Okta--ClientSecret` | `Okta__ClientSecret` |

- Key Vault secret names cannot contain `:`, so `--` stands in for it. ASP.NET Core reads `A__B` as `A:B`.
- Environment variables override `appsettings.json`, so the placeholders are replaced without editing any file.
- The Postgres secret is the **whole** connection string, so the password never appears separately.

`GET /api/config/status` reports `{"postgresConfigured": true, "oktaConfigured": true}`. It is `false` while a placeholder is
still in place, and it **never returns a value**. Every CD stage calls it, so a deploy where secrets were not injected fails.

## Local development

- `appsettings.Development.json` contains **dummy** values only (`dummy-okta-client-id`, `dummy-password-not-real`), so the
  app runs locally with no setup. They are not real and not used outside the Development environment; the file is also excluded from the published image.
- To use real values locally, do **not** edit the file. Use user secrets (stored outside the repo):
  ```bash
  cd src/CicdPoc.Web
  dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=pocdb;Username=me;Password=..."
  dotnet user-secrets set "Okta:ClientSecret" "..."
  ```

## One-time Azure setup (per environment: dev, qa, staging, prod)

Use one Key Vault per environment so lower environments can never read production secrets. Names below are examples.

```bash
ENV=dev                                   # repeat for qa, staging, prod
RG=rg-poc-$ENV
KV=kv-poc-$ENV-<unique-suffix>            # Key Vault names are globally unique

az group create -n $RG -l centralindia
az keyvault create -n $KV -g $RG --enable-rbac-authorization true

# Put the secrets in (values here are placeholders: use the real ones)
az keyvault secret set --vault-name $KV -n "ConnectionStrings--Postgres" --value "Host=...;Port=5432;Database=...;Username=...;Password=..."
az keyvault secret set --vault-name $KV -n "Okta--Domain"       --value "https://your-org.okta.com"
az keyvault secret set --vault-name $KV -n "Okta--ClientId"     --value "..."
az keyvault secret set --vault-name $KV -n "Okta--ClientSecret" --value "..."
```

### Let GitHub read the vault without any stored password (OIDC)

1. Create a **user-assigned managed identity** (or an Entra app registration) for the pipeline, for example `id-poc-github-$ENV`.
2. Add a **federated credential** to it:
   - Issuer: `https://token.actions.githubusercontent.com`
   - Subject: `repo:sanjaybathre-a11y/POC-Project:environment:$ENV` (the GitHub Environment name: `dev`, `qa`, `staging` or `production`)
   - Audience: `api://AzureADTokenExchange`
3. Give the identity **read-only** access to that vault only:
   ```bash
   az role assignment create --assignee <identity-client-id> \
     --role "Key Vault Secrets User" \
     --scope $(az keyvault show -n $KV --query id -o tsv)
   ```

### Tell GitHub which vault belongs to which environment

In the repo: **Settings → Environments → (dev / qa / staging / production) → Environment variables**, add these four.
They are IDs and names, **not secrets**:

| Variable | Value |
|---|---|
| `KEYVAULT_NAME` | the vault for this environment, e.g. `kv-poc-dev-abc123` |
| `AZURE_CLIENT_ID` | client ID of the identity from step 1 |
| `AZURE_TENANT_ID` | your Entra tenant ID |
| `AZURE_SUBSCRIPTION_ID` | the subscription that holds the vault |

No client secret and no password is stored in GitHub.

## Until Azure is set up

If `KEYVAULT_NAME` is empty, the pipeline loads the **mock Key Vault** (`deploy/mock-azure/keyvault-<env>.json`, dummy values under the same
secret names) through the same script. The job summary says `Secrets source: MOCK Key Vault`. Setting `KEYVAULT_NAME` switches to the real vault
with no code change. For a real PROD, set `require-keyvault: true` on the production `load-secrets` step so it fails instead of using the mock.
What is mocked and how to switch over: [MOCK-AZURE.md](MOCK-AZURE.md).

## Rotating a secret

Change the value in Key Vault, then re-run the CD (or restart the app). **No rebuild and no code change.**

## Rules for everyone

- Never put a real secret in `appsettings*.json`, a workflow file, a script, the Dockerfile, an issue or a PR.
- Never log or return a secret value. Use `ConfigStatus` for "is it set?" checks.
- If a real secret is ever committed, treat it as leaked: **rotate it in Key Vault first**, then clean up the history.
- When the app runs on Azure App Service or Container Apps, you can switch to Key Vault references with a managed identity.
  The secret names and the template stay the same.
