# Weeks 7–8 · ApexPost Branch

Use branch `week7-8-maui` and Visual Studio 2026 on Windows with .NET 10 MAUI, Windows App SDK, Android SDK, JDK and an Android emulator installed. Start from the repository root. Use the same migrated local ApexPost database and API user secrets as Week 6. No changes to the server are required.

1. Open Developer PowerShell. Run `powershell -NoProfile -File .\scripts\week7-8\Check-Branch.ps1` to build the client app for both targets and the API. If workloads are missing, install the .NET MAUI workload in Visual Studio Installer.
2. If setting up for the first time, follow the database instructions below and run `.\scripts\partD\Setup-PartD.ps1 -ConnectionString '<your local ApexPost connection string>'` with the actual local connection string. For existing Week 6 setups, keep the current secrets. Trust the Windows development certificate with `dotnet dev-certs https --trust`.
3. For Windows run `dotnet run --project ApexPost.Api --launch-profile https`. Open ApexPost.slnx, choose ApexPost.Branch as the only startup project, Debug, Windows Machine, F5. The app calls https://localhost:7268/.
4. Use a fictional user ID such as ADMIN-DEMO, the local DevelopmentTokens bootstrap key and the Admin or Courier role. The API has no account/password endpoint. To paste the key privately from a second PowerShell window, run the following and clear the clipboard after pasting. Disable clipboard history and sync for this step. Do not share the key, log it or capture it.

```powershell
. .\scripts\partD\Secrets.ps1
Set-Clipboard -Value ((Read-ApiSecrets)['DevelopmentTokens:BootstrapKey'])
# After pasting into the masked entry
Set-Clipboard -Value ''
```

5. For Android stop the Windows API process first. Run `dotnet run --project ApexPost.Api --launch-profile http` in Development with only HTTP port 5278 listening. Select Debug and an Android emulator (API 24+) in Visual Studio and press F5. The emulator reaches host loopback at http://10.0.2.2:5278/. Use only a disposable local lab key and fictional data on this development connection. Do not expose this server to the LAN. A redirect to HTTPS means the HTTPS profile or a redirect port is still active. The token endpoint is loopback-only. A 403 at sign-in requires checking the host connection and profile. Do not disable server checks.
6. For a physical Android phone use the same HTTP profile on your development computer. Enable USB debugging and approve that computer on the unlocked phone. In an Android SDK command prompt run `adb devices`, then `adb reverse tcp:5278 tcp:5278` with just the phone connected. Debug uses http://127.0.0.1:5278/ on physical Android and the emulator address on virtual Android. Verify /swagger on the phone, select the phone in Visual Studio, and run Debug. Repeat forwarding after reconnecting. Remove it with `adb reverse --remove tcp:5278` when finished.
7. Addresses are in [Shipments.cs](ApexPost.Branch/Services/Shipments.cs). For Week 7 sample mode change only `new ApiShipmentDataService()` to `new InMemoryShipmentDataService()` in App.xaml.cs and use dummy entries. Restore live mode before evidence capture.

[Design and API limitations](MAUI-DESIGN.md) · [Live evidence checklist](docs/week7-8/README.md)

AI disclosure. OpenAI Codex drafted the MAUI project, partial typed client, views, commands, build checks and documentation. The implementation adapts the brief to the actual development token endpoint, separates status changes from edits and labels the dashboard as all dates. The learner ran local builds and live checks, reported the missing back action, set up physical Android testing over USB and committed Windows and Android evidence. Codex added explicit back navigation, refreshed bottom-bar command availability and adapted the Debug address for USB. See the linked evidence for observed results.

---

# ApexPost Counter Platform — Weeks 3–5

.NET 10 / C# 14 MVC application, SQL Server + EF Core 10, layered Domain/Application/Infrastructure/Web/Tests. JSON runtime persistence has been removed. No database migration runs automatically on application startup.

## Windows setup (solution root, PowerShell or CMD)

Install a .NET 10 SDK and a private SQL Server Developer/Express/LocalDB instance. The example creates **ApexPostDb**, never a shared training database.

```powershell
dotnet tool restore
dotnet restore ApexPost.slnx
dotnet build ApexPost.slnx --no-restore -warnaserror
dotnet user-secrets set "ConnectionStrings:ApexPost" "Server=(localdb)\MSSQLLocalDB;Database=ApexPostDb;Trusted_Connection=True;TrustServerCertificate=True" --project ApexPost.Web
dotnet user-secrets set "ApexPost:Security:IntegrationApiKeys:0" "REPLACE-WITH-YOUR-LOCAL-KEY" --project ApexPost.Web
dotnet ef migrations script --idempotent --project ApexPost.Infrastructure --startup-project ApexPost.Web --output sql/schema.sql
```

Review **InitialCreate**, **AddStoredProcedures**, **AddMeasuredWorkloadIndexes**, **ReadableCodesAndRetryReceipts** and sql/schema.sql before applying:

```powershell
dotnet ef database update --project ApexPost.Infrastructure --startup-project ApexPost.Web
dotnet run --project ApexPost.Web -- --seed
dotnet run --project ApexPost.Web
```

The seed command is explicit and transactional: 5 branches, 20 staff, 30 positively priced products, 10 zones, 30 rates, 200 historical paid transactions plus postal lines/shipments and payments. Existing configured fictional staff/branch IDs are preserved. Do not import the invalid Week 2 JSON data. Demo opening hours are interpreted in UTC, preserving existing domain semantics. A branch-local timezone policy requires a separate business decision.

## Demo login

Development account names are **clerk**, **manager**, **auditor**, **admin**. Supply passwords through environment variables before starting Visual Studio/the shell, or set their Password keys in user-secrets. No working password is committed.

| Account | Environment variable | Optional user-secret key |
|---|---|---|
| clerk | APEXPOST_CLERK_PASSWORD | ApexPost:DemoAccounts:Accounts:0:Password |
| manager | APEXPOST_MANAGER_PASSWORD | ApexPost:DemoAccounts:Accounts:1:Password |
| auditor | APEXPOST_AUDITOR_PASSWORD | ApexPost:DemoAccounts:Accounts:2:Password |
| admin | APEXPOST_ADMIN_PASSWORD | ApexPost:DemoAccounts:Accounts:3:Password |

Counter clerks can create/pay sales. Corrections require an active Branch Manager at the sale branch (the domain rule is retained). A claimed Administrator role does not bypass the domain's manager check. Stock/product changes require manager/admin policies. Price revisions require Administrator.

## Tests

```powershell
dotnet test ApexPost.slnx
```

Week 5 SQL setup now defaults automatically to installed Windows LocalDB. Each SQL
case owns a separate disposable database; migrations and legacy seed data run in the
test lifecycle, never against ApexPostDb. Missing SQL infrastructure fails clearly
instead of silently skipping. An optional APEXPOST_TEST_SQLSERVER override must
name **master** on a private test server with database-create/drop rights. No override
is needed for the standard Windows run. See the Week 5 section below.

Optional override for a different private test environment:

```powershell
$env:APEXPOST_TEST_SQLSERVER = 'Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True'
dotnet test ApexPost.slnx --filter "Category=SqlServer|Category=WebSql"
```

The environment assignment is PowerShell syntax; in CMD use `set APEXPOST_TEST_SQLSERVER=...`. The SQL tests include real mapping/state round trips, idempotent schema replay, atomic failure rollback, conflicting last-unit checkouts returning HTTP 409, procedures, masked identities, shipping, fixed report query counts, role checks and an audit failure during a successful checkout. Original business-rule tests are preserved.

## Reproduce performance evidence

From the solution root with the same dedicated master test connection:

```powershell
dotnet run --project tools/ApexPost.Evidence
```

This tool creates and deletes **ApexPost_Perf_<random>**, generates fictional scale data, captures actual plans and IO/CPU, tests candidate indexes, saves three generated EF SQL samples, records storage/write costs and demonstrates blocking with two SQL sessions. It never targets ApexPostDb. See PERFORMANCE.md and evidence/. The SSMS companion scripts are in sql/evidence/; the recorded run uses ADO.NET sessions, not screenshots of SSMS.

## Architecture and evidence

- DESIGN.md: dependencies, ER diagram, normalization, SOLID and business decisions.
- docs/adr/0007–0014: eight new decisions, including package security pin.
- PERFORMANCE.md and evidence/: measured results, actual .sqlplan files and raw logs.
- sql/: idempotent schema, three procedures, five reports, atomic sale demonstration and performance scripts.
- IMPLEMENTATION_STATUS.md: tested coverage and remaining review items.

The runtime identity needs narrow table DML and stored procedure EXECUTE, not db_owner. Apply schema changes with a separate deployment identity. See sql/security/RuntimePermissions.sql. The Pkcs package reference pins an existing SqlClient dependency to a patched version; trainer review of this direct package exception is explicitly recorded in ADR 0014. No third-party mapper, mediator, fake-data generator or container package is introduced.

## Post-assessment changes

See [verification instructions](docs/READINESS_VERIFICATION.md) before applying this follow-up.
The varchar-code migration preserves existing numeric data and updates procedures. Back up
ApexPostDb first, and prove the upgrade on a disposable database. Reapply the reviewed runtime
permissions script using the deployment identity so the application can write operation receipts.
The runtime identity must not run migrations or seed data.


## Week 4 Parts B and C — API and generated client

The Week 3 MVC app and Part A offline console still run independently. The new API reuses
Infrastructure registration and its SQL Server DbContext. See API-NOTES.md for the additive
tracking schema and why the counter-sale shipment model is preserved.

Run from the solution root (Visual Studio Developer PowerShell):

```powershell
dotnet tool restore
dotnet restore ApexPost.slnx
dotnet build ApexPost.slnx -warnaserror
dotnet test ApexPost.slnx --no-build
dotnet user-secrets set "ConnectionStrings:ApexPost" "Server=(localdb)\MSSQLLocalDB;Database=ApexPostDb;Trusted_Connection=True;TrustServerCertificate=True" --project ApexPost.Api
dotnet ef database update --project ApexPost.Infrastructure --startup-project ApexPost.Api
dotnet run --project ApexPost.Api --launch-profile https
```

Back up your existing private ApexPostDb before migration; do not run migrations with a runtime
login. Run `sql/security/Week4ApiPermissions.sql` with your deployment identity if using the
restricted ApexPostRuntime role. Connection strings are not committed to appsettings.json.

Open https://localhost:7268/swagger in Development. Try every endpoint with fictional data;
ApexPost.Api.http gives success and failure examples for both versions. Save screenshots under
evidence/week4-partBC. The API does not seed fake counter sales to satisfy tracking POSTs.

**OpenAPI** is the language-neutral API contract (paths, schemas, responses and operation IDs).
**Microsoft.AspNetCore.OpenApi** is .NET's built-in generator, configured with AddOpenApi and
MapOpenApi plus document/operation transformers. **Swagger UI** is the browser interface that
renders that contract and sends Try it out requests. Only the SwaggerUI package is installed;
there is no AddSwaggerGen or second schema generator. Documents/UI are mapped in Development
only; hiding documentation does not authorize requests. Part D adds authentication.

Exports are committed in contracts/v1.json and contracts/v2.json. See VERSIONING.md for breaking
changes, deprecation and the proposed sunset. To regenerate while the API runs:

```powershell
.\tools\Refresh-ApiContracts.ps1
dotnet run --project ApexPost.Client.Console
```

The consumer defaults to https://localhost:7268; override APEXPOST_API_BASE_URL for another
private environment. It registers the generated client through AddHttpClient, creates/fetches a
shipment, uploads two scans, and catches the generated typed exception for a missing shipment.
Keep APX-00000000 absent for that deliberate 404 demonstration. Generated files remain untouched;
custom serialization lives in a partial class. NSwag is pinned in .config/dotnet-tools.json.

SQL tests create/drop separate ApexPost_Test_* databases, never ApexPostDb:

```powershell
$env:APEXPOST_TEST_SQLSERVER = "Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True"
dotnet test ApexPost.slnx --no-build
```

Zero skipped SQL tests is required for a complete persistence verification. Inspect the new
migration before applying it. No EnsureCreated or automatic startup migration is introduced.

## Week 4 Part D

See [PARTD-START-HERE.md](PARTD-START-HERE.md) for API security and MAUI setup. Earlier API requests now require a bearer token. Use ApexPost.Mobile.slnx for the native app; ApexPost.slnx is the portable server/test solution.


## Week 5 — testing strategy, TDD, BDD and evidence

Verified code revision: `adc53976c978ff1a2f185b1eef0f88284fde9dac`
(`week5-testing`, automatic legacy SQL setup and per-test database isolation).
Windows execution on 15 November 2026 recorded **197 passed, 0 failed, 0 skipped**.
The build recorded **0 warnings and 0 errors**. The committed logs record one full-suite run, rather than a sum of targeted runs
or a Reqnroll dry run.

| Test project | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| ApexPost.Tests | 99 | 0 | 0 |
| ApexPost.Api.Tests | 30 | 0 | 0 |
| ApexPost.Courier.Integration.Tests | 19 | 0 | 0 |
| ApexPost.IntegrationTests | 19 | 0 | 0 |
| ApexPost.UnitTests | 22 | 0 | 0 |
| ApexPost.Specs | 8 | 0 | 0 |
| **Total** | **197** | **0** | **0** |

Evidence:
- [Full build after SQL cleanup](evidence/week5/build-after-sql-cleanup.txt), 20.15 seconds.
- [Full suite after SQL cleanup](evidence/week5/tests-after-sql-cleanup.txt).
- [Strategy and reflection](TESTING-STRATEGY.md).
- [TDD history and rule](TDD-LOG.md).
- [Actual Copilot prompts, reviews and mutation evidence](COPILOT-LOG.md).
- [Five-minute viva preparation](docs/week5/VIVA-NOTES.md).
- [Requirement-to-evidence map and remaining limits](docs/week5/REQUIREMENT-COVERAGE.md).

### Run all backend tests

Prerequisites: .NET 10 SDK, installed Windows SQL Server Express LocalDB and the
native Couchbase Lite dependency supplied by the existing package. Open the normal
ApexPost.slnx solution, not ApexPost.Mobile.slnx. No MAUI workload, manually running
API, JWT, application user-secret, manual database creation or seed command is
required for tests. Initial restore may need package-feed access.

From the repository root in PowerShell:

```powershell
dotnet restore ApexPost.slnx
dotnet build ApexPost.slnx --no-restore -m:1 -warnaserror
# Run only after the build succeeds:
dotnet test ApexPost.slnx --no-build -m:1 --logger "console;verbosity=minimal"
```

To reproduce the recorded automatic LocalDB path, use a shell without
APEXPOST_TEST_SQLSERVER set. Do not set REQNROLL_DRY_RUN for the real suite. An
explicit private test-server override is supported on other environments; protect
its credentials in local/CI configuration. No production server may be used.
Missing engines are failures, not silently skipped integration coverage.

To record fresh evidence without overwriting the submitted run:

```powershell
New-Item -ItemType Directory -Force evidence/week5 | Out-Null
dotnet build ApexPost.slnx -m:1 -warnaserror 2>&1 | Tee-Object evidence/week5/build-rerun.txt
# Run only after the build succeeds:
dotnet test ApexPost.slnx --no-build -m:1 --logger "console;verbosity=minimal" 2>&1 | Tee-Object evidence/week5/tests-rerun.txt
```

### Fast and focused runs

```powershell
# 22 isolated tests; no SQL server or real HTTP:
dotnet test ApexPost.UnitTests -m:1
# 15 native Couchbase cases, without SQL:
dotnet test ApexPost.IntegrationTests -m:1 --filter "FullyQualifiedName~CouchbaseRepositoryTests"
# Four real API/SQL cases:
dotnet test ApexPost.IntegrationTests -m:1 --filter "FullyQualifiedName~ShipmentApiDatabaseTests"
# Eight real API/SQL BDD scenarios:
dotnet test ApexPost.Specs -m:1
```

Test Explorer discovers the same cases. The Reqnroll extension helps feature
editing/navigation; the existing NuGet integration supplies generation/runtime.
Do not commit generated obj/*.feature.cs files. Dry runs are binding checks only.

### What the evidence proves and what remains

New coverage includes the Delivered-details rule, Moq outbox interaction/cancellation,
tracking and weight boundaries, fake-handler client contracts, real Couchbase durability
and queries, real API/SQL persisted outcomes, and business-readable Reqnroll scenarios.
SQL helpers create/drop a uniquely named database per test/scenario; native tests own
private temporary directories. No test was deleted to obtain the passing count.

Preserve RED `bb70931`, GREEN `d11b3d8` and REFACTOR `2262c0b` in Git history. Merge
week5-testing through a normal merge commit into this repository's default **master**
branch when ready; do not squash or rebase away the evidence. The assignment calls
the target main; master is this repository's established equivalent. The merge has
not been claimed as completed by these documents.

**Known limitation:** some retained legacy tests still use current time, timer delays,
asynchronous audit polling or process-wide test configuration. SQL state isolation
has been corrected, but a passing run does not establish complete determinism. See
TESTING-STRATEGY.md section 7. No measured code-coverage percentage is claimed.

## Week 6 Blazor Admin in Visual Studio

1. Check out `week6-security-admin` and open `ApexPost.slnx`.
2. Configure and migrate the local SQL Server database using the setup above. Configure the API's local SQL connection and JWT secrets using the existing [Part D setup](PARTD-START-HERE.md). Trust the ASP.NET Core HTTPS development certificate with `dotnet dev-certs https --trust`.
3. In Visual Studio, set the solution to **Multiple startup projects** and start `ApexPost.Api` and `ApexPost.Admin` with their HTTPS profiles. The Admin app defaults to `https://localhost:7286` and calls `https://localhost:7268`. Change `Api:BaseAddress` in Admin settings if the API port changes.
4. Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\partD\Copy-DevelopmentToken.ps1 -Role Admin -CourierId ADMIN-DEMO` from the solution root. Paste the local Admin token into the sign-in form.
5. Follow the [feature walkthrough](ADMIN-PANEL.md) and [evidence index](docs/week6/README.md).

AI usage disclosure. OpenAI Codex assisted with Week 6 implementation, testing and documentation.
