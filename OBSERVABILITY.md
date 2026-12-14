# Week 6 observability

API and Web host startup use Serilog for request completion events. The event template contains the HTTP method, route template, response code and elapsed milliseconds. Request properties are selected explicitly. The sinks are Console and a daily rolling file under each project's `logs` directory, with seven retained files. Configuration controls severity thresholds. Machine, environment, internal actor ID and correlation or trace ID are enriched at the request boundary.

Keep user and courier identifiers fictional for this lab. Request logs omit raw URLs, query strings, headers and bodies. Application code must keep Authorization headers, passwords, API keys, recipient information and exception messages out of log properties. The API error handler logs only an unexpected exception's type and trace ID. The admin HTTP client removes default URL logging.

The API exports telemetry through Azure Monitor OpenTelemetry when `ApplicationInsights:ConnectionString` is supplied out of band. Its application instrumentation adds the `shipments.scans.upload` activity with a batch count and the `apexpost.scans.accepted` counter with the accepted count after successful upload. It attaches neither scan notes nor IDs to those instruments. The exporter collects request and dependency telemetry; verify dataset privacy and scopes before enabling export for real traffic.

Set the connection string using API user secrets. Start API and Admin over HTTPS and use a fictional shipment. ASP.NET Core and HttpClient use W3C trace propagation. Inspect the admin client request's `traceparent`, then correlate the same trace ID in the API completion event and the Azure Monitor transaction view. Upload a fictional batch using the courier client to see the custom activity and metric.

The `Request_log_omits_credentials_personal_data_and_raw_urls` regression checks that a valid W3C trace ID and HTTP status reach the rolling JSON log while the token, API key, query value and recipient name are omitted.

Live Azure Monitor trace, metric and exception screenshots are pending a configured private telemetry resource.

## Local structured request evidence

The [Serilog JSON screenshot](docs/week6/screenshots/serilog-shipment-request.png) records a shipment-list `GET` in Development with HTTP `200`, elapsed time of approximately `4253.09 ms`, and separate `TraceId`, `SpanId`, and `CorrelationId` fields. The trace and correlation IDs match in this event. The log also shows the route template and the demo actor identifier. This is one API request sample, not a latency benchmark or a cross-component trace. The corresponding Admin-to-API trace and exported custom metric remain pending.
