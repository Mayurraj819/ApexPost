# Week 6 quality report

Baseline source is commit `fb201ee484a3d1a0038f98bcb5d7062ecc195`. Run the baseline in a detached worktree, and run the comparison in the feature branch. Use the same scanner, rules, coverage inputs and new-code definition. Establish or record the baseline before importing the comparison.

| SonarQube measurement | Baseline | Feature branch |
|---|---|---|
| Quality gate | Pending analysis | Pending analysis |
| Bugs, vulnerabilities, hotspots and smells | Pending analysis | Pending analysis |
| Coverage and duplication | Pending analysis | Pending analysis |
| Technical debt and ratio | Pending analysis | Pending analysis |
| Cognitive complexity of `UploadAsync` | Pending analysis | Pending analysis |

Configure a proposed gate with new-code coverage of at least 70%, no new Critical or Blocker findings, and 100% review of new security hotspots. Record the exact conditions supported by the local edition. On Community Build, analyze baseline first on the same project if branch analysis is unavailable. No Sonar rules were suppressed.

With SonarScanner for .NET installed and local SonarQube running, set a local process environment variable `SONAR_TOKEN` and execute the following from each checkout root. Point SQL-backed tests at a private test instance. Set `APEXPOST_TEST_SQLSERVER` as described in the existing integration test instructions.

```powershell
dotnet sonarscanner begin /k:"apexpost-week6" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="$env:SONAR_TOKEN" /d:sonar.cs.opencover.reportsPaths="TestResults/**/coverage.opencover.xml"
dotnet build ApexPost.slnx --no-incremental
dotnet test ApexPost.slnx --no-build --collect "XPlat Code Coverage;Format=opencover" --results-directory TestResults
dotnet sonarscanner end /d:sonar.token="$env:SONAR_TOKEN"
```

The baseline currently stops during audit because the cryptography dependency is vulnerable. For the historical Sonar measurement only, add the same private Coverlet collector reference in the six test projects in the detached worktree and use `-p:NuGetAudit=false` on the baseline build after capturing its failed audit separately. Keep audit enabled on the feature branch.

The shipment service separates route/time rejection from scan identity comparison, replacing an inline compound condition while preserving the existing retry transaction. Shipment list projection indexes the latest scans by shipment ID, avoiding repeated linear scans of the results. The API handler removes an environment-specific branch that exposed unexpected exception messages. These are source changes. Sonar rule IDs, measured threshold results and screenshots require the dashboard export.

## Automated verification

The .NET 10 solution built with SDK analyzers enabled, with zero warnings and zero errors. NuGet found no vulnerable packages in the 17 restored solution projects at verification time. The full test run on Linux exercised the API transport, Blazor form posts through a test API transport, courier integration, and existing unit tests. The SQL-backed tests require a private SQL Server configured through `APEXPOST_TEST_SQLSERVER`; the same 35 cases failed at database setup on the baseline and branch. The OpenCover outputs are partial until those tests can run against SQL Server.

## Initial baseline snapshot

The first SonarQube scan used baseline commit `fb201ee` in the `apexpost-week6` project. [Baseline dashboard screenshot](docs/week6/screenshots/sonarqube-before-overview.webp).

| Overall metric | Observed baseline |
|---|---:|
| Quality gate | Passed |
| Total issues | 72 |
| Duplications | 1.6% |
| Coverage displayed | 0.0% (no coverage report imported) |
| Lines of code | About 6.7k |

The [baseline Overall Code summary](docs/week6/screenshots/sonarqube-before-summary.webp) shows 2 open Security issues (B), 37 open Reliability issues (D), and 33 open Maintainability issues (A). It also shows 0 accepted issues and 0 security hotspots. Technical debt, method-level complexity, coverage import and the feature-branch comparison still need evidence.
