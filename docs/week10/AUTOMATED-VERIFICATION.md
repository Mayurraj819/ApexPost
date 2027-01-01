# Week 10 automated verification — 1 January 2027

These are actual AI-assisted automated checks, not personal lab evidence. They were run against the Week 10 branch, not against a personal device or the user's local SQL Server.

## Week 10 build and test results

Verified code commit: [8aae238](https://github.com/Mayurraj819/ApexPost/commit/8aae238d081a8a8a72f54be9d10904c43082261f).

Full GitHub Actions run: [Week 10 API, SQL and MAUI verification](https://github.com/Mayurraj819/ApexPost/actions/runs/53134404716).

| Check | Actual result |
|---|---|
| API build (.NET 10) | Passed; 0 warnings, 0 errors |
| API tests including isolated SQL Server LocalDB | 46 passed, 0 failed, 0 skipped |
| Production Couchbase Lite repository tests (4.1.2) | 3 passed, 0 failed, 0 skipped |
| MAUI Windows build | Passed; 0 warnings, 0 errors |
| MAUI Android build without Firebase credentials | Passed; 0 warnings, 0 errors |
| MAUI Android Firebase-enabled code compile | Passed; 0 warnings, 0 errors |

The native Couchbase tests additionally passed locally on Linux (3/3); 42/42 non-SQL API tests passed locally. Both cloud and development checks used the actual project source.

Job logs and artifacts are available in the workflow run:
- [API / SQL / Couchbase job](https://github.com/Mayurraj819/ApexPost/actions/runs/53134404716/job/164537907397): `week10-api-test-logs`, including TRX results and console logs.
- [Windows MAUI job](https://github.com/Mayurraj819/ApexPost/actions/runs/53134404716/job/164537907410): `week10-maui-windows-log`.
- [Android MAUI job](https://github.com/Mayurraj819/ApexPost/actions/runs/53134404716/job/164537907074): `week10-maui-android-log` (both builds).
- [Actual selected console result lines](automated-results.txt) are retained in this repository because workflow artifacts have limited retention.

### What the additional Week 10 tests actually verify

- Two concurrently repeated intake requests use independent DbContexts and create exactly one SQL intake and one idempotency receipt.
- Real authenticated HTTP creates one shipment and five intakes; each request is replayed with the same key, and the same body and response are returned. SQL assertions confirm exactly five intake rows and five keys associated with the issued device ID; a changed-content replay returns 409.
- A bad intake condition returns 400. A stale version in a status PATCH returns 409 with the current server version.
- The actual Couchbase database survives close/reopen with five queued creates and five queued intakes, each with its own stable GUID. The queue is ordered and completion survives reopen.
- Cached contact details are masked, pending local status is not overwritten by a refresh, and conflict replacement uses a new logical key/current version.
- Native notification collection changes are observed, duplicate IDs are ignored, the newest 50 persist, and read/unread and clear behavior work.

### Failures found and fixed during verification

The first cloud run exposed a CI target-framework override and an outdated contract snapshot. A second run found Android API-level guard analyzer errors on Firebase-enabled compilation. Local native repository tests also exposed queries that used the default collection rather than the named collections. These issues were corrected; the final run above was successful. The v2 OpenAPI snapshot and generated client were regenerated using the actual API and NSwag. No tests were deleted or disabled to obtain the Week 10 pass.

## Earlier-week regression

See the dedicated [full earlier-week regression workflow](https://github.com/Mayurraj819/ApexPost/actions/runs/53134644146), running the complete earlier test projects with private SQL Server on Windows. 

| Earlier test project | Passed | Failed | Skipped |
|---|---:|---:|---:|
| ApexPost.Tests | 99 | 0 | 0 |
| ApexPost.UnitTests | 22 | 0 | 0 |
| ApexPost.Courier.Integration.Tests | 19 | 0 | 0 |
| ApexPost.IntegrationTests | 19 | 0 | 0 |
| ApexPost.Specs | 8 | 0 | 0 |
| Earlier-week total | 167 | 0 | 0 |

**Combined total across seven test projects: 216 passed, 0 failed, 0 skipped.** Local reruns are not double-counted. The full legacy regression passed on Windows, including MVC tests which cannot run without SQL Server in the Linux workspace.

## Still not verified by automated testing

- Android installation and runtime behavior on the participant's own phone, permission/refusal behavior, Firebase configuration and real delivery/tap in all three states. Compiling the Firebase code does not validate FCM registration or live delivery.
- Airplane mode, app process restart, reconnect/resume/send-now behavior, retry timings and real UI banners, unread count and permission states on the phone. Repository close/reopen tests validate local persistence only, not Android lifecycle or connectivity.
- Windows Notifications UI runtime behavior and screenshot, physical platform SecureStorage/backup behavior, and participant's SQL Server screenshot.
- The trainer-provided ApexPost Courier Xamarin.Forms migration (Parts D–F), actual participant decisions (Part G) and personal evidence (Part H). The DeviceHub sample previously supplied is not the specified Courier project; the source must be confirmed before migrating.
- The Firebase notification+data background history cannot guarantee persistence of an untouched system notification until it is tapped; see the design note.

No personal device screenshot, recording, timing measurement or no-AI declaration has been fabricated. No real Firebase config, credentials, FCM or access tokens were supplied for these automated checks.
