# Week 9 evidence checklist — pending actual runs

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
using its HTTP profile for Android DEBUG (port 5278), and HTTPS profile for Windows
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
- 60–90 second screen recording: scan → details → photo/GPS intake → details → three
  dispatch bag scans → summary.

## Part G — personal writing required
Measure D1–D8 using the assignment instructions, screenshots and your device. Write
DECISIONS.md yourself; AI must not compose it. For each decision include considered
options, actual measurements, chosen approach, trade-off and future improvement.
For D1 three actual scan attempts and paper/screen/Windows. For D2 compare same image
original/stored bytes shown by app. For D3 use Medium/High on both indoor and outdoor
locations, three tries each and record actual elapsed ms/accuracy. Do not use estimated
or invented measurements. For D4 use device permission settings as needed to reproduce.
For D5 pre-create the conflict fixture and capture results. D6 observe route/object/return
behavior; D7 test default/edited limit and rejected duplicate/unknown; D8 test Windows.
Write one handwritten line per decision, sign/date and photograph the paper in UC2;
copy the actual captured photo as docs/week9/decisions-handwritten.jpg.

## Submission
Add actual evidence to this directory; name screenshots with UC, platform, theme and scenario.
Review the rubric in the lab and WEEK9-DESIGN.md. Only merge the Week 9 PR after builds,
regression tests, device evidence and your own decisions file are complete.
