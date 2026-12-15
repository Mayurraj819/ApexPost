# Week 6 debugging log

| Investigation | Code location | Hypothesis to verify | Evidence status |
|---|---|---|---|
| Data-specific duplicate tracking conflict | `ShipmentsV2Controller.Create` and `ShipmentApiService.CreateAsync` | Submitting a tracking number that already exists should produce a conflict while leaving the original shipment in place. | Conditional breakpoint and manual conflict outcome captured. The full Windows test suite passed. |
| Shipment list CPU cost | `ShipmentApiService.ListAsync` | The old projection repeatedly traversed the latest-scan result. Compare CPU usage for the same seeded page before and after the indexed lookup. | Baseline and post-refactor CPU captures recorded. A matched benchmark remains pending. |
| Dump triage | Running local ApexPost API | Identify a retained object or blocked thread from a repeatable symptom with a heap snapshot and stack evidence. | Capture and root cause pending |

For each completed investigation record the symptom, hypothesis, tools, observed evidence, root cause, fix and the relevant regression result. Keep dump files outside Git. Store screenshots or redacted command output in `docs/week6/`.


## Investigation 1 — Duplicate tracking conflict

The [shipment list](docs/week6/screenshots/admin-shipment-list.webp) shows the tracking number before the duplicate attempt. The [duplicate form screenshot](docs/week6/screenshots/duplicate-tracking-message.webp) shows the same number and the unique-value conflict message. The developer separately reported hitting the v2 shipment GET breakpoint while investigating the details flow. That breakpoint verified the read path. The duplicate screenshot verifies the user-visible conflict, while the failing persistence step and exact HTTP status were not shown in the capture.

## Investigation 2 — Shipment-list CPU profiling

The developer reported that the shipment page loaded quickly on repeat. We used Visual Studio's CPU Usage Call Tree to check whether the list path appeared in the API profile. The [recorded call tree](docs/week6/screenshots/visual-studio-shipment-list-cpu.png) is filtered to `ListAsync` and shows ApexPost Infrastructure and API frames. A visible matching Infrastructure row shows Total CPU **1 (0.35%)** and Self CPU **0 (0.00%)**. The capture contains truncated names and a symbol-file warning.

This post-refactor sample confirms that the request path appeared during profiling. It provides too few samples to classify `ListAsync` as a bottleneck or quantify the indexed lookup's effect. A comparable baseline capture under the same workload is still needed for a measured before/after claim. CPU samples also do not measure elapsed time waiting on SQL Server.

### Baseline API CPU capture

The developer checked out baseline commit `fb201ee`, confirmed the v2 shipment list returned HTTP 200 in Swagger, and attached the CPU profiler to the process listening on API port 7268. The [baseline call tree](docs/week6/screenshots/visual-studio-shipment-list-cpu-baseline.png) shows ApexPost API and Infrastructure frames in the Database category, with a visible Infrastructure row showing 25 Total CPU units (4.61%) and 0 Self CPU units. Symbol resolution warnings and truncated labels prevent attributing that number to a specific method with certainty.

The earlier Week 6 trace used Admin page reloads. This baseline trace used direct Swagger requests. The captures support two separate observations and do not quantify a CPU change between revisions. A matched comparison requires direct v2 list requests on both revisions with the same data, request count, and capture method.

### Investigation 3 — Managed dump triage

The developer captured a dump of the running Week 6 API and opened it in Visual Studio with the managed debugger. The [Threads and Call Stack screenshot](docs/week6/screenshots/visual-studio-apexpost-api-dump-threads.webp) shows 25 threads and the selected main thread waiting on an async operation at `Program.cs:126` (`app.Run()`).

For a running ASP.NET Core host, this stack is consistent with waiting for shutdown. It does not demonstrate a hung request, retained object, deadlock, or memory leak. This is a reference snapshot. A root-cause investigation still requires a repeatable symptom and evidence from that state. The raw dump remains local.

### Conditional breakpoint evidence

The [Visual Studio capture](docs/week6/screenshots/duplicate-tracking-conditional-breakpoint.webp) shows the API paused in `ShipmentsV2Controller.Create` at the call to `service.CreateAsync`. The breakpoint condition is `request.TrackingNumber == "APX-75138167"`, and Watch shows the same tracking number. Combined with the earlier form screenshot for that number, it documents both the incoming request at the API and the user-visible duplicate conflict. The breakpoint is before persistence and does not show the underlying exception or HTTP response. The [Windows full-suite result](QUALITY-REPORT.md#windows-full-suite-verification) separately records 205 passed, 0 failed and 0 skipped.
