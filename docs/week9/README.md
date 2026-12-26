# Week 9 verification and evidence checklist

## Verified results

The [Windows label report](../../evidence/branch-label-windows.md) records the first-chance
exception, the fix and two successful visits to the label from shipment details.
The [QR](../../evidence/branch-label-QR_CODE.png) and [Code 128](../../evidence/branch-label-CODE_128.png)
bitmaps both decoded to `APX-12345678`. UC4 still needs a phone scanning the laptop display.
The original [source audit](source-audit.txt) predates the Windows verification.

Both MAUI targets compiled with zero warnings and errors after the manual scanner
changes. All 22 tests in `ApexPost.UnitTests` passed. The SQL regression run reported
failures. An isolated rerun of the catalog and stock test timed out opening its
LocalDB test database before reaching the assertions.

The Android Debug APK with embedded assemblies ran on the Realme 9 Pro
(RMX3471, Android 14) against the local API over USB forwarding on port 5278.

| Check | Observed result and evidence |
| --- | --- |
| UC1 camera permission | [Camera denial](uc1-android-light-camera-denied.png) shows the manual fallback, disabled torch and Open settings action. |
| UC1 manual input | [Nine digits](uc1-android-light-invalid-tracking.png) stayed visible and kept lookup disabled. An unknown valid number opened the [prefilled creation form](uc1-android-dark-unknown-prefilled.png) without saving a shipment. |
| UC2 intake | [Location disabled](uc2-android-dark-location-disabled.png) shows feedback and disabled Save. After location was enabled, Counter intake displayed a 67 ms High fix with 100 m reported accuracy. The [handwritten parcel photo](uc2-android-intake-photo.png) showed 3,478,712 original bytes and 115,824 stored bytes. Saving with condition Good returned to shipment details. The record reappeared after a cold launch. In a fresh draft, [retaking the photo](uc2-android-retake-after.png) replaced the [initial capture](uc2-android-retake-before.png) and removed its temporary file. [Remove photo](uc2-android-draft-photo-removed.png) cleared the draft image and deleted the replacement file. The saved intake and its original photo and GPS remained intact. |
| UC3 dispatch bag | Manual entry accepted three shipments, grouped them by city, and rejected one duplicate and one unknown number in the [open bag](uc3-android-light-grouped-and-rejections.png). The [closed bag](uc3-android-light-closed-summary.png) retained the counts and start/close times. A separate run lowered the default limit from 20 to 5, kept [five shipments](uc3-android-dark-five-item-limit.png) and displayed “Bag full” on the next valid manual entry. |
| UC4 label | QR and Code 128 both rendered on the mobile label in [Light](uc4-android-light-shipment-label.png) and [Dark](uc4-android-dark-shipment-label.png). The student confirmed physically scanning both symbols from the laptop. The Realme bag scanner showed the [decoded tracking number](uc4-android-camera-decode.png) `APX-12345678`, accepted it once and rejected repeats. |
| UC5 CSV import | After the Android picker fix, the [preview](uc5-android-preview.png) showed 7 valid and 5 invalid rows. The [import result](uc5-android-import-http409.png) showed six creates and one HTTP 409 for the existing fixture `APX-90000001`. A separate run was cancelled during its first request and the API logged HTTP 499. After correcting the generic cancellation feedback, the [retest](uc5-android-import-cancelled.png) showed the first row as Verify with a cancellation message, six rows still Ready and no failures or creates. |
| UC6 nearest branch | The Realme displayed a High accuracy fix in 169 ms with 25 m reported accuracy. All eight distances were in ascending order. Tapping the first result opened Amravati details at 283.01 km. |
| UC7 report | The [empty report](uc7-android-dark-empty-report.png) displayed zero records and disabled export. After saving the intake, the report showed one parcel and Good: 1. The phone saved a 159-byte CSV and readback confirmed one record for `APX-12345678`, condition Good, populated GPS fields, reported accuracy 100 m and photo yes. The [export evidence](uc7-android-daily-export-redacted.csv) preserves the row with latitude and longitude redacted. |
| Theme | [Settings](settings-android-dark.png) shows the selected Dark preference. The phone was returned to its original System theme and bag limit of 20 after testing. |

## Checks to run for the screenshot submission

| Flow | Check | Evidence still needed |
| --- | --- | --- |
| UC1 | Paste `apx-123456789` in manual entry. All nine digits must remain visible and lookup must stay disabled. Remove the final digit and submit. | Existing details, unknown number with prefilled form, trainer QR and camera timing |
| UC2 | Verify a shipment, retake a photo, save and restart. | Photo sizes, condition, GPS, persisted local details and permission outcomes |
| UC3 | Scan three distinct shipments, repeat one, then try an unknown number. Test capacity separately so it cannot mask the lookup. | Grouped bag, rejection counts, edited limit and timed summary |
| UC4 | Display the shipment label and scan both symbols from another device. | Physical scan including the phone status bar |
| UC5 | Preview the sample before creating anything. Follow the fixture instructions below. | Preview, progress, actual server responses and cancellation |
| UC6 | Obtain a fresh location and open the nearest result. | Eight branches in ascending distance order and selected branch details |
| UC7 | Compare the saved CSV with today's local intake records. | Summary, exported file and row count |

Keep the phone status bar visible when required. Exclude credentials, tokens and unrelated customer data from submissions.

Do not submit placeholder screenshots or fabricate device measurements.

## Initial build and setup (Windows PowerShell)
From repository root, install .NET 10 and Android/Windows MAUI workloads via Visual Studio.
```powershell
git fetch origin
git switch week9-branch-ops
git pull --ff-only
dotnet build ApexPost.Branch/ApexPost.Branch.csproj -f net10.0-windows10.0.19041.0
dotnet build ApexPost.Branch/ApexPost.Branch.csproj -f net10.0-android
```
Use the existing API database/JWT/account setup from Weeks 7–8. Start the API
using its HTTP profile with the documented development-only
`BranchLogin__AllowLocalHttp=true` process setting for Android DEBUG (port 5278),
and HTTPS profile for Windows
(port 7268). Android emulator uses 10.0.2.2. On physical Android with USB debugging use:
```powershell
adb devices
adb reverse tcp:5278 tcp:5278
```
Use the existing branch account; do not expose credentials or tokens in evidence.
Windows uses the trusted HTTPS development certificate.

## CSV fixture
Before importing samples/shipments.csv, create **APX-90000001** via the normal app
or existing API (fictional sample recipient, valid phone, city, weight). Confirm it
exists in details. This precondition is essential: do not claim a 409 without it.
Use a clean test database or regenerate numbers APX-90000002 to APX-90000007 if they
already exist. Preview should contain seven valid rows and five invalid rows (tracking,
name, phone, weight, file duplicate). With fixture present, expect six creates and
one server conflict in a clean database; record actual outcome. Try cancel on a separate
run / fresh tracking numbers; already submitted requests may have committed.
Do not claim an API 400 when local validation prevented the request.

## Evidence to capture (Android light and dark)
- UC1 camera preview; existing shipment; unknown valid tracking and prefilled create;
  trainer QR raw decoded value (only when your trainer gives your personal code).
- UC2 handwritten parcel label with name, date, ApexPost Week 9; photo, condition,
  current GPS, local details after returning and after restarting. Retake/remove.
- UC3 grouped bag with several accepted items, duplicate and unknown rejected, limit,
  closed summary with counts and times.
- UC4 generated QR and Code128 on laptop and phone scanning laptop label, status bar visible.
- UC5 valid/invalid groups, progress, real 409 and any real API 400, cancellation.
- UC6 eight branches sorted by current distance; tap branch.
- UC7 day summary and actual saved CSV.
- System/Light/Dark settings; camera and location denied once and permanently, Open settings.
- Windows manual scan, photo pick, location support/unavailable, CSV pick/save, barcode generation.
- The trainer confirmed that screenshots are sufficient for this submission. Use
  the screenshots of the scan, intake and bag flows as the evidence sequence.

## Part G — personal writing required
Measure D1–D8 using the assignment instructions, screenshots and your device. The
trainer confirmed that a typed `DECISIONS.md` is sufficient. Write the decisions
yourself. For each decision include considered
options, actual measurements, chosen approach, trade-off and future improvement.
For D1 three actual scan attempts and paper/screen/Windows. For D2 compare same image
original/stored bytes shown by app. For D3 use Medium/High on both indoor and outdoor
locations, three tries each and record actual elapsed ms/accuracy. Do not use estimated
or invented measurements. For D4 use device permission settings as needed to reproduce.
For D5 pre-create the conflict fixture and capture results. D6 observe route/object/return
behavior; D7 test default/edited limit and rejected duplicate/unknown; D8 test Windows.
Use the [measurement worksheet](measurements.md) to collect the observations
before writing. The parcel photo already collected for UC2 is separate evidence.

## Submission
Add actual evidence to this directory; name screenshots with UC, platform, theme and scenario.
Review the rubric in the lab and WEEK9-DESIGN.md. Only merge the Week 9 PR after builds,
regression tests, device evidence and your own decisions file are complete.
