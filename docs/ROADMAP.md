# Roadmap: after the demo

What is deliberately not in the POC yet, in a sensible order.

| # | Item | Why | Needs |
|---|---|---|---|
| 1 | **Azure switch-over**: real Key Vaults, Container Apps, PostgreSQL, real deploy step | replaces the two mocked parts. Steps: [MOCK-AZURE.md](MOCK-AZURE.md) | Azure subscription |
| 2 | **Infrastructure as code** (Bicep or Terraform) for the four environments | environments are reproducible and reviewed like code | after 1 |
| 3 | **Quality gate** (SonarCloud or SonarQube) on pull requests | slide 7 step 5 asks for quality scans; today only CodeQL and an advisory code-style check run | Sonar organisation and token |
| 4 | **Browser tests** (Playwright) in QA, and a performance or DAST test (k6, OWASP ZAP) | today QA runs HTTP integration checks only | a deployed URL, so after 1 |
| 5 | **Monitoring and alerts** (Application Insights) and a post-release watch | the deck's "monitor" step; today only health checks | after 1 |
| 6 | **Image signing and provenance verification** (cosign), verified before each deploy | provenance and an SBOM are produced today but not verified | after 1 |
| 7 | **Database**: migrations (for example EF Core) and the DB refresh step from the deck | Postgres is configured but the app does not use it yet | decision on the DB approach |
| 8 | **Pin third-party Actions to commit SHAs** | Dependabot already proposes updates; pinning is the stricter standard | none |
| 9 | **Feature flags** for unfinished work | the branching strategy relies on them | decision on a flag service |
| 10 | **Automatic rollback** when PROD health checks fail after a release (today the Rollback workflow is started by a person) | closes the loop on "monitor, roll back" | after 1 and 5 |
| 11 | **Notifications** (Teams or Slack) when approval is needed or a stage fails | people should not have to watch the Actions tab | webhook |
| 12 | **Rules as code** for rulesets and environments | today they are set by hand in the UI | admin token |
| 13 | **Licence** | no licence is set; choosing one is the owner's call | owner decision |
