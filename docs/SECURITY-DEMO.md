# Security demo: what GitHub catches before anything is merged

**This branch (`feature/113-security-demo-findings`) is a demo. It is never merged and never deployed.**
It holds deliberately insecure sample code and one old package, so the platform's security tools have something to find.
All credentials are made-up placeholders.

## What is on this branch

| Finding | Where | Caught by | Where to see it |
|---|---|---|---|
| Code weaknesses: SQL injection, cross-site scripting, path traversal, open redirect, log forging, unsafe deserialization, XML external entity, and code-quality issues (empty catch, unused variable) | `src/CicdPoc.Web/SecurityDemo/InsecureExamples.cs` | **Code scanning (CodeQL)** | Pull request checks, and Security, Code scanning |
| A package with a published vulnerability (`Newtonsoft.Json` 12.0.1, fixed in 13.0.1) | `src/CicdPoc.Web/CicdPoc.Web.csproj` | **Vulnerable package gate** in CI #1 (blocks the merge) | Pull request, check **Quality and security scans** (red) |
| A secret in a file | made live by `scripts/demo-secret-push.sh` (values are generated when you run it, never stored in the repo) | **Secret scanning and push protection** | Blocked at push, then Security, Secret scanning |

## Walkthrough (about 5 minutes)

1. **Pull request.** Open the demo pull request. Point at the red **Quality and security scans** check: the vulnerable package is named in the log, and the merge is blocked. This is the gate working.
2. **Code scanning on the pull request.** Open the **CodeQL** check. It reports the new alerts. Open one (for example SQL injection): GitHub shows the exact line, the data flow from the user input to the dangerous call, and how to fix it.
3. **Security tab.** Go to **Security, Code scanning**. Filter by branch: `branch:feature/113-security-demo-findings`. Show the alert list with severities.
4. **Secret scanning.** In your clone run `./scripts/demo-secret-push.sh`. It builds a throwaway branch with made-up secret-looking values and pushes it. Push protection blocks the push (error `GH013`) before the secret reaches the repository. To also show the alert: open the link GitHub prints, choose **It's used in tests**, and push again. The alert then appears under **Security, Secret scanning**. Rehearse this once before the demo.
5. **Message for the client.** Problems are found while the change is still a pull request. Nothing reaches `develop` or `main`, so nothing reaches production.

## Clean up
Close the pull request without merging and delete the branch. Nothing on `develop` or `main` is affected.

The secret demo branch (`feature/114-secret-scan-demo`) only exists if you allowed the push. Delete it too, and close the alert in Security, Secret scanning (reason: used in tests).
