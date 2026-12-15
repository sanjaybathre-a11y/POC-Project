# Demo runbook: CI/CD flow end to end (about 25 minutes)

**Message for the client:** *one change travels from a developer's branch to production through automatic checks and two human
sign-offs, and the exact same artifact is what gets released. Azure is the only part still mocked.*

## Before the demo (do once, then re-check the day before)

| Check | Where |
|---|---|
| Rulesets are as intended: PR + required checks on `develop` (the 1-approval requirement is **off for now**, see step 4); `main` has only delete and force-push blocked, so the pipeline can promote to it | Settings, Rules |
| Required reviewers on `staging` (QA lead) and `production` (release manager) | Settings, Environments |
| Secret `PROMOTE_TOKEN` exists (admin fine-grained token, Contents read and write) | Settings, Secrets and variables, Actions |
| Squash merge only, branches deleted after merge | Settings, General |
| Dependabot alerts and security updates on; private vulnerability reporting on | Settings, Code security |
| Last pipeline run on `develop` is green | Actions tab |
| Reviewer and release manager are available during the demo | people |
| Optional: make the GHCR package public so the client can pull the image | Packages, Package settings |
| Backup: keep one completed run open in a tab in case something is slow | Actions tab |

Timing: CI #1 takes about 2 minutes. CI #2 with the image scan and the four stages takes about 6 minutes plus approval time.
Start the PR early and narrate while it runs.

## The demo

### 1. The rules (2 min)
- Open **Settings, Rules**: nobody pushes to `develop` directly; changes need a PR and green checks (and one approval, once that rule is switched back on). `main` can only be changed by the pipeline.
- Show the README flow diagram and the 11 steps mapped to files.
- *Say:* the process is enforced by the platform, not by good intentions.

### 2. Make a change on a branch (3 min)
```bash
git switch develop && git pull
git switch -c feature/201-demo-change
# edit src/CicdPoc.Web/Components/Pages/Home.razor: change a sentence
git commit -am "Demo change" && git push -u origin feature/201-demo-change
```
Open the PR to `develop`. *Show:* the PR template checklist.

### 3. CI #1 on the pull request (3 min)
- Checks run: PR hygiene, build and unit tests (with the coverage gate), quality and security scans, CodeQL, script checks.
- Open the **Build and unit tests** summary: tests passed, coverage report.
- *Optional failure demo:* push a branch named `my-change`. PR hygiene fails with a clear message. Rename it and carry on.

### 4. Peer review (2 min)
- With the 1-approval rule **on**: show **Merge** disabled ("review required"), the reviewer approves, the button unlocks. Squash merge, branch auto-deleted.
- With the rule **off** (current setup): the PR can merge once the checks are green. Say that peer approval is a one-setting switch
  (Settings, Rules, `PR_Rule`, "Require approvals") that is off only for the POC, and show the CODEOWNERS file.
- *Say:* the checks cannot be skipped; the approval requirement is policy you can turn on per branch.

### 5. CI #2: build once (4 min)
- Open the **CI 2 + CD - develop** run: full tests, one versioned image, published to the registry.
- Open the summary: the **versioned artifact** (version, commit, image, digest and the `docker pull` command), the **Trivy image scan**, and the **SBOM** and security reports artifact.
- In **Artifacts** at the bottom of the run page, open `versioned-artifact-<version>`: it is the receipt for the image. The image itself sits in the container registry (the repository's **Packages**), which a run's Artifacts list does not show.
- *Say:* this is the only time the application is built. Everything after this moves this exact image.

### 6. CD: DEV, QA, then sign-off (4 min)
- DEV smoke tests and QA integration tests run on the real container.
- Open any stage: the **mock Azure deployment** summary and the `deployment-<env>` artifact. It shows what a real deploy would apply, with
  secrets as Key Vault references only.
- The run pauses at **STAGING**: the QA lead approves.

### 7. Release (3 min)
- At **PROD** the release manager approves. The job fast-forwards `main` to the tested commit (same commit, no rebuild), runs the health checks, then publishes
  a **GitHub Release** with generated notes and the image digest.
- Open the **Promotion summary**: one digest across all stages.
- *Say:* what was tested is what shipped.

### 8. See it running (2 min, optional)
```bash
docker run -p 8080:8080 -e DEPLOY_ENVIRONMENT=DEMO ghcr.io/sanjaybathre-a11y/poc-project:<version>
```
Open `http://localhost:8080`: the home page shows the version and commit. `GET /api/config/status` shows secrets reported as configured, never their values.

### 9. Roll back (2 min)
- **Actions, Rollback, Run workflow**: pick an environment and leave the version as `previous` (or type one, for example `1.0.12`; a leading `v` is fine). Choosing the latest release shows a warning, because an environment that already runs it will not change. It finds the earlier release,
  pulls that existing image (no rebuild), shows a **mock Azure rollback** summary and the `rollback-<env>` artifact, and runs the health checks.
- Needs at least two releases, so run the pipeline twice before the demo. The Rollback workflow is listed in the Actions tab only once it exists on `main`,
  which happens at the first successful release.

### 10. Security tab (2 min)
- Show Dependabot, secret scanning with push protection, code scanning (CodeQL), and the `SECURITY.md` control table.

### 11. Wrap-up (2 min): what is mocked and what comes next
- Real: everything except Azure Key Vault and the Azure deployment, both mocked behind one switch each ([MOCK-AZURE.md](MOCK-AZURE.md)).
- Next: the Azure switch-over, a quality gate, browser tests and monitoring ([ROADMAP.md](ROADMAP.md)).

## If something goes wrong
| Symptom | Likely cause | Quick answer |
|---|---|---|
| Merge button stays disabled | no approval yet, or a check still running | wait for the reviewer; open the PR checks |
| Rollback fails with "no earlier release" | fewer than two releases exist | run the pipeline once more, or type a version |
| Pipeline waits at STAGING or PROD | the approval is waiting for a reviewer (that is the design) | the reviewer approves in the run page |
| PROD fails at "Promote the tested commit to main" | `main` ruleset requires a PR, or `PROMOTE_TOKEN` is missing | see the pre-demo table above |
| Image scan fails on CRITICAL | a real finding | open the report in the summary; this is the gate working. Relax `BLOCK_ON` only if the finding is accepted. |
| Trivy cannot download its database | registry rate limit | re-run the job |
