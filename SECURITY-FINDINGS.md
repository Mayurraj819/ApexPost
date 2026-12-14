# Week 6 security findings

| ID | Tool | Category | Location | Severity | Status | Fix commit and reasoning |
|---|---|---|---|---|---|---|
| SEC-01 | NuGet audit | Vulnerable dependency | `ApexPost.Api/ApexPost.Api.csproj`, Microsoft.Bcl.Cryptography reference | High | Fixed | [Implementation commit](https://github.com/Mayurraj819/ApexPost/commit/4867037af7037e27753ad5de3daddbb2f7d3b321). The baseline resolved 10.0.2. The feature branch explicitly resolves patched 10.0.16. |
| SEC-02 | Source review and API regression test | Information disclosure | `ApexPost.Api/Errors/ApiExceptionHandler.cs`, unexpected-error branch | Medium | Fixed | [Implementation commit](https://github.com/Mayurraj819/ApexPost/commit/4867037af7037e27753ad5de3daddbb2f7d3b321). Generic HTTP 500 detail in every environment. Logs record exception type and trace ID. |
| SEC-03 | Source review | SQL injection | `ShipmentApiService.cs`, locking read, and `SqlOperations.cs`, stock procedure | Informational | False positive for the inspected call sites | EF Core `FromSql` and `ExecuteSqlAsync` accept interpolated formattable strings and parameterize the arguments. Raw execution in the performance harness is fed checked-in lab scripts. |
| SEC-04 | Source review | XSS | Admin shipment and scan components, MVC Razor views | Informational | Reviewed | Admin output uses Razor encoding, including API error details. The reviewed production views contain no `Html.Raw` or `MarkupString` call sites. |
| SEC-05 | Source review | Insecure storage | `CourierBootstrap.cs`, `CourierDatabase.cs`, `ShipmentScanMapper.cs` | Medium | Accepted risk for this fictional lab | MAUI token uses platform secure storage. The Couchbase Lite data store persists scan metadata and notes without app-level encryption. Keep real personal data out of this store. |
| SEC-06 | Source and Git history review | Hardcoded secrets | Historical `ApexPost.Web/appsettings.Development.json` | Medium | Rotation status unverified | `b74ab49` contains old demo account password settings. Historical integration-key settings also appear in `b74ab49`, `5d215ab` and `5ffe9f0`. Current credentials belong in local user secrets or environment variables. Confirm the old values were lab-only with the owner, and rotate any that were reused. |
| SEC-07 | SonarQube `S6444` | Regex execution timeout | `TrackedShipment.cs`, tracking validation (line 40 in scan) | Not visible in capture | Fixed, verified by rescan | Added a 100 ms timeout and retained the existing pattern. [Finding](docs/week6/screenshots/sonarqube-s6444-tracking.webp). |
| SEC-08 | SonarQube `S6444` | Regex execution timeout | `TrackedShipment.cs`, phone validation (line 66 in scan) | Not visible in capture | Fixed, verified by rescan | Added the same timeout and retained the existing pattern. [Finding](docs/week6/screenshots/sonarqube-s6444-phone.webp). |

The feature branch audit command was `dotnet package list --project ApexPost.slnx --no-restore --vulnerable --include-transitive`. NuGet reported no vulnerable packages across the 17 solution projects from the configured NuGet source. The .NET SDK analyzers were enabled during verification.

The original screenshots capture the two findings before remediation. [Fix commit](https://github.com/Mayurraj819/ApexPost/commit/b0ceb67bb13e39b95e8ecfab8dc2b2cfe51bf195). The [post-fix SonarQube Issues view](docs/week6/screenshots/sonarqube-after-s6444.webp) shows zero Security issues with Open and Confirmed statuses selected. Five isolated shipment validation checks passed after the change.

## Burp testing

The [Burp Proxy HTTP history capture](docs/week6/screenshots/burp-local-swagger-http-history.png) verifies setup against the developer's localhost API: `GET /swagger/index.html` returned HTTP 200 over TLS on `localhost:7268`, with loopback IP `127.0.0.1` and Burp listener port `8080`. This is a proxy connectivity check. The unauthenticated and authenticated shipment-list checks are recorded below. Other manual security checks remain pending. The API automated tests cover token authentication, role authorization, courier upload ownership, cache behavior and the content-type header. Automated results do not establish Burp history or screenshots.

### Missing bearer token

| Request | Expected | Actual | Evidence |
|---|---|---|---|
| `GET https://localhost:7268/api/v2/shipments` without an Authorization header | `401 Unauthorized` and a Bearer challenge | `401 Unauthorized`, `WWW-Authenticate: Bearer`, `application/problem+json`, and `X-Content-Type-Options: nosniff` | [Burp request and response](docs/week6/screenshots/burp-shipments-missing-token-401.png) |

The response contains a trace ID and reports that a valid, unexpired bearer token is required. No shipment data is shown. The `nosniff` check applies to this API response.

### Valid Admin bearer token

| Request | Expected | Actual | Evidence |
|---|---|---|---|
| `GET https://localhost:7268/api/v2/shipments` with a valid local Admin JWT in Swagger | `200 OK` | Burp history shows `200` for the authenticated request and the earlier `401` for the same route | [Burp HTTP history](docs/week6/screenshots/burp-shipments-admin-token-200.png) |

Only the history rows were captured for the authenticated call. The bearer token was kept out of the screenshot.

### Web app response headers

Burp captured HTTP 200 over TLS for the unauthenticated Web sign-in page on `https://localhost:7269/account/login?ReturnUrl=%2F`.

| Header | Observed value |
|---|---|
| `Content-Security-Policy` | `default-src 'self'; frame-ancestors 'none'; form-action 'self'` |
| `X-Content-Type-Options` | `nosniff` |
| `Strict-Transport-Security` | `max-age=15552000; includeSubDomains` |
| `X-Frame-Options` | `DENY` |
| `Referrer-Policy` | `no-referrer` |
| `Cache-Control` | `no-cache, no-store` |

The [cropped Burp response screenshot](docs/week6/screenshots/burp-web-https-response-headers.png) shows the request and HTTP 200 history row, CSP, HSTS, nosniff, frame protection, referrer policy, and a correlation ID. Cache-Control was transcribed from the original response. The crop excludes the antiforgery cookie value. This was a sign-in page response before a session was established. The authentication-cookie attributes were checked separately below.

### Web authentication-cookie attributes

A successful local demo login through Burp returned `302` for `POST /Account/Login`, followed by `200` for `GET /Home/Dashboard`. The 302 response issued `ApexPost.Auth` with `Path=/`, `Secure`, `HttpOnly`, and `SameSite=Lax`, as observed in the raw response. The original capture contains part of the authentication cookie value, so this report records only its attributes.

## Targeted automated security regression

The [Windows test run](docs/week6/screenshots/windows-security-regression-14-passed.png) filtered `ApexPost.Api.Tests` to `SecurityTests` and `AdminSessionTests`: **14 passed, 0 failed, 0 skipped**. The visible passing cases cover partner-key enforcement, role and courier ownership checks, omission of credentials and personal data from logs, and a controlled unexpected failure that omits exception details from the response. The HTTP 403 and HTTP 500 entries are expected test scenarios. This is automated regression evidence, separate from manual Burp observations.
