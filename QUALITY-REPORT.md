# Week 6 quality report

Baseline source is commit `fb201ee484a3d1a0038f98bcb5d7062ecc195`. Run the baseline in a detached worktree, and run the comparison in the feature branch. Use the same scanner, rules, coverage inputs and new-code definition. Establish or record the baseline before importing the comparison.

| SonarQube measurement | Baseline | Feature branch |
|---|---|---|
| Quality gate | Passed | Passed |
| Open Security / Reliability / Maintainability issues | 2 / 37 / 33 | 2 / 39 / 42 |
| Coverage and duplication | No coverage imported / 1.6% | 74.2% / 1.7% |
| Technical debt and ratio | Not captured | 0 / 0.0% (latest scan) |
| Cognitive complexity of `UploadAsync` | Pending analysis | Pending analysis |

Configure a proposed gate with new-code coverage of at least 70%, no new Critical or Blocker findings, and 100% review of new security hotspots. The gate actually applied by the local instance is documented below. On Community Build, analyze baseline first on the same project if branch analysis is unavailable. No Sonar rules were suppressed.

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

The [baseline Overall Code summary](docs/week6/screenshots/sonarqube-before-summary.webp) shows 2 open Security issues (B), 37 open Reliability issues (D), and 33 open Maintainability issues (A). It also shows 0 accepted issues and 0 security hotspots. Baseline technical debt and method-level complexity still need evidence. Coverage import was verified in the separate baseline scan below.

## Week 6 feature comparison

[Week 6 Overall Code summary](docs/week6/screenshots/sonarqube-week6-summary.webp). This was the `week6` analysis version of the same `apexpost-week6` project.

| Overall metric | Baseline | Week 6 |
|---|---:|---:|
| Quality gate | Passed | Passed |
| Security open issues | 2 (B) | 2 (B) |
| Reliability open issues | 37 (D) | 39 (D) |
| Maintainability open issues | 33 (A) | 42 (A) |
| Accepted issues | 0 | 0 |
| Duplication | 1.6% | 1.7% |
| Coverage | No report imported | 74.2% |
| Lines of code | About 6.7k | About 7.2k |

The data shows two additional Reliability issues and nine additional Maintainability issues alongside an increase in analyzed lines. The screenshot does not identify which findings are on New Code. This initial baseline scan imported no coverage. The subsequent coverage-enabled baseline is documented below. The Overall Code Week 6 hotspot count, technical debt and method-level complexity measurements remain to be captured.

## Week 6 New Code summary

[New Code dashboard screenshot](docs/week6/screenshots/sonarqube-week6-new-code.webp). The dashboard labels the New Code period **Since baseline**.

| New Code metric | Reported result |
|---|---|
| New issues | 0 |
| Accepted issues | 0 |
| Security hotspots | 0 |
| Coverage | Insufficient lines to compute |
| Duplication | Not computed |

The reported zero applies to SonarQube's configured New Code scope. Overall Reliability and Maintainability counts increased, so verify the scope against the Git diff before treating zero new issues as evidence for the entire branch. The 74.2% coverage figure applies to Overall Code.

## Post-remediation SonarQube rescan

The [post-fix Issues screenshot](docs/week6/screenshots/sonarqube-after-s6444.webp) shows 79 Open or Confirmed issues, with 0 Security, 39 Reliability and 40 Maintainability issues. The earlier Week 6 scan showed 2 open Security issues. Both `S6444` findings were addressed in the [regex timeout commit](https://github.com/Mayurraj819/ApexPost/commit/b0ceb67bb13e39b95e8ecfab8dc2b2cfe51bf195). The [post-fix Overall Code summary](docs/week6/screenshots/sonarqube-week6-post-fix-summary.webp) confirms the quality gate and coverage for this rescan.

| Overall metric | Baseline | Week 6 before regex fix | Week 6 after regex fix |
|---|---:|---:|---:|
| Quality gate | Passed | Passed | Passed |
| Security issues | 2 (B) | 2 (B) | 0 (A) |
| Reliability issues | 37 (D) | 39 (D) | 39 (D) |
| Maintainability issues | 33 (A) | 42 (A) | 40 (A) |
| Coverage | No report imported | 74.2% | 74.4% |
| Duplication | 1.6% | 1.7% | 1.7% |

The observed coverage difference between the two Week 6 analyses is 0.2 percentage points. The screenshot alone does not establish the cause. The initial baseline had no coverage report. See the subsequent coverage-enabled comparison below.

## Windows full-suite verification

After removing the incomplete local Application Insights setting, the targeted Admin session rerun returned 6 passed. The subsequent Windows solution run recorded in the [test summary screenshot](docs/week6/screenshots/windows-full-suite-205-passed.png) reports **205 succeeded, 0 failed, 0 skipped**. The test duration was 67.0 seconds and the overall build succeeded in 71.0 seconds.

Command used: `dotnet test ApexPost.slnx --logger "trx" --results-directory TestResults-Week6-Rerun`. This is a separate Windows run from the earlier cloud test run that could not initialize SQL-backed tests. The TRX files remain local. The result does not verify live Azure export.

## Three maintainability findings addressed

The [before screenshot](docs/week6/screenshots/sonarqube-maintainability-findings-before.webp) records the three SonarQube findings below. Source changes are in commit `d6dcffe`. The post-fix Issues capture is linked below.

| Finding | Severity shown | Change |
|---|---|---|
| Boolean `&` in `TransactionsController.Actor` | Blocker | Evaluate both claim parsers in separate statements and combine their results with `&&`. Both `out` parameters are still assigned. |
| Global `AdminProgram` declaration | Info | Declare the Blazor test entry-point marker in `ApexPost.Admin`. |
| Repeated redirect status array in `AdminPanelTests` | Info | Use a shared static readonly array for the 302/303 assertions. |

The prior 205-pass Windows run predates these changes. Record the subsequent build, test, and analysis outcomes separately.

### Maintainability rescan

The [post-fix Issues screenshot](docs/week6/screenshots/sonarqube-maintainability-findings-after.webp) shows 32 open or confirmed Maintainability issues, down from 40 in the before screenshot, and zero displayed effort for those filtered findings. The previous Blocker, global Admin type finding, and line-25 redirect array finding are absent from the visible top-priority list. An array finding remains at line 52 in `AdminPanelTests.cs`, on a different expression. The aggregate decrease does not establish attribution for every closed issue. The [Overall Code summary from the same rescan](docs/week6/screenshots/sonarqube-maintainability-rescan-summary.webp) shows 74.2% coverage, 1.7% duplication, 0 open Security issues (A), 38 Reliability issues (D), 32 Maintainability issues (A), 0 accepted issues, and 0 Security Hotspots. The [Overview for this rescan](docs/week6/screenshots/sonarqube-maintainability-rescan-gate.webp) verifies **Quality Gate Passed**, **70 overall issues**, **74.2% overall coverage**, and **1.7% duplication**. The screenshot confirms the configured gate outcome. It does not display the individual gate thresholds.

## Assigned quality gate and conditions

The [project gate assignment](docs/week6/screenshots/sonarqube-assigned-quality-gate.webp) confirms that ApexPost follows the instance default, **Sonar way (Built-in)**. The [condition settings](docs/week6/screenshots/sonarqube-sonar-way-conditions.webp) show four conditions on New Code:

| Metric | Condition |
|---|---|
| Issues | 0 new issues |
| Security hotspots | All new hotspots reviewed |
| Coverage | At least 80.0% |
| Duplicated lines | At most 3.0% |

The latest recorded gate result is Passed. The 74.2% coverage figure is Overall Code. The captured New Code view reported insufficient lines to compute coverage. A gate named Week6 Training Quality Gate is visible in the list, but the project assignment screenshot shows Sonar way as the active gate.

## Week 6 technical debt measures

The [Maintainability Measures capture](docs/week6/screenshots/sonarqube-maintainability-debt.webp) reports **0 New Code debt**, **0.0% New Code debt ratio**, and an **A New Code maintainability rating**. The [Overall Code debt-ratio capture](docs/week6/screenshots/sonarqube-overall-debt-ratio.webp) reports **32 issues**, **0 debt**, **0.0% debt ratio**, and an **A maintainability rating**. Baseline debt and debt ratio were not captured. Open issues remain even though the reported remediation effort is zero in this snapshot.

## Coverage-enabled baseline comparison

The [separate baseline dashboard](docs/week6/screenshots/sonarqube-baseline-with-coverage.webp) records version `fb201ee` in `apexpost-week6-baseline`. To collect coverage, Coverlet 6.0.4 was added locally to the six original test projects in the detached baseline worktree, matching the Week 6 collector version. The original baseline overview remains the record of the scan without imported coverage.

| Overall metric | Coverage-enabled baseline | Latest Week 6 scan |
|---|---:|---:|
| Quality gate | Passed | Passed |
| Issues | 72 | 70 |
| Security issues | 2 | 0 |
| Coverage | 74.6% | 74.2% |
| Duplication | 1.6% | 1.7% |

The latest overall coverage is 0.4 percentage points lower than the measured baseline. The two revisions have different code and test sets, and the dashboard percentages are rounded. This comparison shows the reported coverage at each revision and does not attribute the change to a specific file or test. The baseline screenshot does not show an exact test count or technical debt figures.
