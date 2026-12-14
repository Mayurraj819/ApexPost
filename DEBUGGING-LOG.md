# Week 6 debugging log

| Investigation | Code location | Hypothesis to verify | Evidence status |
|---|---|---|---|
| Data-specific duplicate tracking conflict | `ShipmentsV2Controller.Create` and `ShipmentApiService.CreateAsync` | Submitting a tracking number that already exists should produce a conflict while leaving the original shipment in place. | Manual outcome captured. Conditional breakpoint or trace evidence and a regression result are still pending. |
| Shipment list CPU cost | `ShipmentApiService.ListAsync` | The old projection repeatedly traversed the latest-scan result. Compare CPU usage for the same seeded page before and after the indexed lookup. | Source refactor completed. Visual Studio CPU or Events capture pending. |
| Dump triage | Running local ApexPost API | Identify a retained object or blocked thread from a repeatable symptom with a heap snapshot and stack evidence. | Capture and root cause pending |

For each completed investigation record the symptom, hypothesis, tools, observed evidence, root cause, fix and the relevant regression result. Keep dump files outside Git. Store screenshots or redacted command output in `docs/week6/`.


## Existing evidence for investigation 1

The [shipment list](docs/week6/screenshots/admin-shipment-list.webp) shows the tracking number before the duplicate attempt. The [duplicate form screenshot](docs/week6/screenshots/duplicate-tracking-message.webp) shows the same number and the unique-value conflict message. The developer separately reported hitting the v2 shipment GET breakpoint while investigating the details flow. That breakpoint verified the read path. The duplicate screenshot verifies the user-visible conflict, while the failing persistence step and exact HTTP status were not shown in the capture.
