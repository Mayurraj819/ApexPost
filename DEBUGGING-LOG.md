# Week 6 debugging log

| Investigation | Code location | Hypothesis to verify | Evidence status |
|---|---|---|---|
| Data-specific batch rejection | `ShipmentApiService.UploadAsync` and `GetRejectionReason` | A particular scan can be rejected before it reaches persistence. Compare the scan route and UTC timestamps in a conditional breakpoint. | Visual Studio session pending |
| Shipment list CPU cost | `ShipmentApiService.ListAsync` | The old projection repeatedly traversed the latest-scan result. Compare CPU usage for the same seeded page before and after the indexed lookup. | Source refactor completed. Visual Studio CPU or Events capture pending. |
| Dump triage | Running local ApexPost API | Identify a retained object or blocked thread from a repeatable symptom with a heap snapshot and stack evidence. | Capture and root cause pending |

For each completed investigation record the symptom, hypothesis, tools, observed evidence, root cause, fix and the relevant regression result. Keep dump files outside Git. Store screenshots or redacted command output in `docs/week6/`.
