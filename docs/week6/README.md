# Week 6 evidence

| Requirement | Code and evidence |
|---|---|
| A1 Quality and coverage | `ApexPost.slnx`, Week 5 test projects, `ShipmentApiService.cs`, [quality report](../../QUALITY-REPORT.md) |
| A2 Static review | API packages and error handler, EF Core SQL, Razor output, mobile storage, [security findings](../../SECURITY-FINDINGS.md) |
| A3 Dynamic evidence | API security tests provide automated authorization and response coverage. Manual Burp evidence remains pending. |
| A4 Debugging | [Debugging log](../../DEBUGGING-LOG.md) |
| A5 Logs and telemetry | API and Web `Program.cs` and `appsettings.json`, API `ShipmentTelemetry.cs`, [observability](../../OBSERVABILITY.md) |
| B1–B4 Blazor Admin | `ApexPost.Admin`, `GET /api/admin/session`, v2 shipment controller, [admin walkthrough](../../ADMIN-PANEL.md) |

## Local Admin verification

The following outcomes were reported by the developer during the Visual Studio walkthrough. Screenshots and a local test report have not been attached.

| Check | Reported result |
|---|---|
| Solution build and startup | Build succeeded. The API and Blazor Admin both opened locally. |
| Admin sign-in and shipment list | Signed in with a development Admin JWT and saw two shipments in Created status. |
| Shipment details | The Visual Studio breakpoint in the v2 shipment GET action was hit after restarting under the debugger. |
| Duplicate shipment | Developer marked the duplicate submission check complete. The exact response and screenshot were not provided. |
| Sign-out and protected route | Developer confirmed the protected shipment page redirected to sign-in after signing out. |
| Create, update, delete and scan history | Walkthrough steps were covered. Specific local outcomes and screenshots were not provided. |

Place actual SonarQube, debugger, observability and admin screenshots here as they are captured. Use fictional data and redact credentials or identifiers before saving. Dumps, raw logs, test result output and scanner caches stay local.

AI usage disclosure. OpenAI Codex assisted with repository inspection, implementation, regression tests and draft documentation.
