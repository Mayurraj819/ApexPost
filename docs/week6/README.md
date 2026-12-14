# Week 6 evidence

| Requirement | Code and evidence |
|---|---|
| A1 Quality and coverage | `ApexPost.slnx`, Week 5 test projects, `ShipmentApiService.cs`, [quality report](../../QUALITY-REPORT.md) |
| A2 Static review | API packages and error handler, EF Core SQL, Razor output, mobile storage, [security findings](../../SECURITY-FINDINGS.md) |
| A3 Dynamic evidence | API security tests provide automated authorization and response coverage. Manual Burp evidence remains pending. |
| A4 Debugging | [Debugging log](../../DEBUGGING-LOG.md) |
| A5 Logs and telemetry | API and Web `Program.cs` and `appsettings.json`, API `ShipmentTelemetry.cs`, [observability](../../OBSERVABILITY.md) |
| B1–B4 Blazor Admin | `ApexPost.Admin`, `GET /api/admin/session`, v2 shipment controller, [admin walkthrough](../../ADMIN-PANEL.md) |

## Local Admin and Courier evidence

| Check | Screenshot | Observed result |
|---|---|---|
| Admin sign-in and list | [Shipment list](screenshots/admin-shipment-list.webp) | The signed-in panel lists two shipments in Created status. |
| Shipment details | [Details](screenshots/admin-shipment-details.webp) | The details page opens. The developer also reported hitting the v2 GET action breakpoint in Visual Studio. |
| Shipment update | [Before](screenshots/admin-shipment-details.webp) · [After](screenshots/admin-updated-shipment.webp) | The same shipment shows an updated address. |
| Shipment creation | [Shipment list](screenshots/admin-shipment-list.webp) | A Created record is visible. The successful create request and its HTTP status were not captured. |
| Shipment deletion | [List before](screenshots/admin-shipment-list.webp) · [List after](screenshots/admin-list-after-delete-check.webp) | The earlier shipment is absent from the later list. The DELETE request and its HTTP status were not captured. |
| Admin scan history | [Scan history](screenshots/admin-scan-history.webp) | Two scan events are visible with UTC timestamps. The sort button is present. |
| Duplicate tracking | [Duplicate message](screenshots/duplicate-tracking-message.webp) | The form displays the unique-value conflict message. The browser screenshot does not show the HTTP status. |
| API error feedback | [Generic error](screenshots/api-response-error.webp) | The form displays a generic API response error. The cause and HTTP status are undetermined. |
| Protected route after sign-out | [Sign-in redirect](screenshots/protected-route-sign-in.webp) | The browser shows the sign-in page with the shipment URL in the return parameter, matching the developer's sign-out check. |
| Courier sync | [Courier Windows client](screenshots/courier-synced-scans.webp) | The client displays zero pending scans and three synced records. This screen does not exercise mobile secure storage. |

The developer reported a successful local solution build and startup of both the API and Blazor Admin. SonarQube, manual Burp, Visual Studio investigations, live telemetry and mobile secure-storage evidence remain pending.

Place actual SonarQube, debugger, observability and admin screenshots here as they are captured. Use fictional data and redact credentials or identifiers before saving. Dumps, raw logs, test result output and scanner caches stay local.

AI usage disclosure. OpenAI Codex assisted with repository inspection, implementation, regression tests and draft documentation.
