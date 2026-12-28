# Week 9 — Branch Operations Toolkit

The Branch project keeps the Week 7–8 account sign-in and uses the existing generated
ApexPost.Client via ApiShipmentDataService. No API, persistence, or generated-client
source is changed. The repository's default branch is master; the assignment's "main"
means this default branch.

## Route table

| Route | Page / model | Parameters | Caller |
| --- | --- | --- | --- |
| //dashboard | Dashboard / DashboardModel | none | bottom bar / flyout |
| //shipments | Shipments / ShipmentsModel | none | dashboard / bottom bar |
| //new | Form / FormModel | none | dashboard / flyout |
| //settings | Settings / SettingsModel | none | bottom bar / flyout |
| shipment-details | Details / DetailsModel | trackingNumber | list, scanner (relative replacement) |
| shipment-edit | Form / FormModel | trackingNumber, edit=true | details |
| shipment-create | CreateShipmentPage / FormModel | trackingNumber | missing scan result |
| scanner | Scanner / ScannerModel | purpose=find, intake, bag; bag object in bag mode | global bottom bar, dashboard, intake, dispatch bag |
| intake | Intake / IntakeModel | trackingNumber; scannedValue on return | details, scanner |
| dispatch-bag | Bag / BagModel | scannedValue on return | dashboard |
| bag-summary | BagSummary / BagSummaryModel | DispatchBag | close bag (relative replacement) |
| label | Label / LabelModel | trackingNumber | details |
| csv-import | CsvImport / CsvImportModel | none | dashboard |
| branch-finder | BranchFinder / BranchFinderModel | none | dashboard |
| day-report | DayReport / DayReportModel | none | dashboard |

AppShell registers these routes once. IQueryAttributable receives query parameters in
ViewModels, not page constructors. Shipment details reloads from the API by ID.
Scanner returns scannedValue through GoToAsync("..", new ShellNavigationQueryParameters).
Bag passes the same in-session object with single-use ShellNavigationQueryParameters;
summary receives its session timestamps, items, duplicate/unknown counts. The scanner
replaces its page with ../shipment-details or ../shipment-create. The bag closes by
replacing itself with ../bag-summary. The object is in-memory, not an API entity.

## Toolkit changes

Before (the Week 7–8 version):
```csharp
private string user = "";
public string User { get => user; set { SetProperty(ref user, value); Recheck(); } }
public AsyncRelayCommand Submit { get; }
```
After:
```csharp
[ObservableProperty, NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
private string user = "";

[RelayCommand(CanExecute = nameof(CanSubmit), AllowConcurrentExecutions = false)]
private Task Submit() => Run(async () => { /* account login */ });
```
Screen retains application-specific busy/error/session handling but derives from Toolkit
ObservableObject. Commands.cs (custom ObservableObject, RelayCommand, AsyncRelayCommand)
is removed. EventToCommandBehavior loads pages on appearing; generated commands perform
navigation and operations. Import uses CancellationToken and generated ImportCancelCommand;
typed service forwards the token to the generated API client. Form and settings options
are explicitly TwoWay. XAML declares types on pages, views, templates and explicit
source bindings; XC0022/XC0025 are errors and source binding compilation is enabled.

### Converters and behaviors
BadgeColor (legacy shipment status); PhotoPathConverter (local image or parcel placeholder);
CoordinatesConverter (hemisphere representation); DistanceConverter (metres/km);
CsvStateConverter (result color). Toolkit InvertedBoolConverter and IsNotNullConverter
are used in the file picker and label. TrackingNumberBehavior uppercases and marks
invalid tracking text; valid submissions require APX plus exactly eight ASCII digits.
NumericRangeBehavior marks weight outside 0.1–70. The new IntakeNotesEditor receives
platform-specific EditorHandler mapping; the Editor style uses OnPlatform height.

## Use cases
| UC | Device flow | Windows alternative / permission denial |
| --- | --- | --- |
| UC1 | Android permission on scanner entry; camera overlay, torch, manual number, raw decoded value and elapsed ms; 404 offers prefilled form | Do not instantiate unsupported live camera scanner; pick a QR/Code 128 image (native Windows bitmap decoding with ZXing) or enter tracking manually. Open settings on Android refusal |
| UC2 | Camera permission at capture; retake/remove draft photo; Android resize option with original/stored byte counts; GPS permission at button, Medium/High and 20s timeout | pick existing image instead of camera; attempt location only when requested, show unavailable/denied message |
| UC3 | Same scanner, continuous API lookup, feedback, grouped list, limit from preferences; duplicates and unknowns rejected | Manual number and selected barcode image work; Android vibration only |
| UC4 | Generate both QR and Code128 in high contrast with city, tracking, weight | generation available on Android/Windows; display/capture label for print, no printer SDK |
| UC5 | FilePicker Android MIME / WinUI extension filters; strict header, quoted CSV, bounded row count, grouped preview; API errors on row; cancellable serial requests | same import workflow, no runtime camera/GPS permission |
| UC6 | bundled fictional 8-branch coordinates; current GPS; calculate straight-line distances and sort | attempt location and handle disabled/unsupported, no fabricated fallback position |
| UC7 | local-day report; Toolkit FileSaver, CSV including location and photo yes/no | system save picker supports Windows, cancellation/error shown |

Permission helper records prior request and checks Android rationale for likely permanent denial;
the Open settings action is available on camera and location screens. Android manifest
declares camera, coarse/fine GPS, vibration and camera optional hardware. Windows manifest
declares webcam and location. Windows is unpackaged in the existing project; system
settings and hardware availability determine actual behavior.

## Themes
App.xaml merges Colors, LightTheme, DarkTheme and Styles. Fixed palette accents and
spacing use StaticResource; theme-sensitive canvas, panel, ink, muted and danger are
overridden in the root ResourceDictionary, used through DynamicResource. Button
AppThemeBinding follows the requested theme. Settings persists System/Light/Dark using
Preferences, and RequestedThemeChanged reapplies the active palette. Label white background
and black bars are intentionally fixed for scanning contrast.

## Data and API gaps
- The existing V2 create contract accepts client tracking numbers, validates format and
weight, and the API may return 400 or 409. Import checks file duplicates locally; an
existing server tracking number must still be sent to exercise real HTTP 409.
- Photo/GPS intake records are device-local JSON in AppDataDirectory (serialized through a
semaphore and temp-file replacement); photos in intake-photos. Retake/remove deletes the
uncommitted draft. Saved records remain until explicit storage cleanup/uninstall; no API
photo upload/receive-at-counter endpoint is added.
- Dispatch bags are session-only; no API bag endpoint or synchronization is invented.
- Branch list is illustrative local data, not an API-managed branch directory.
- CSV reports are local-device intake reports, not a server-wide report.
- Camera decode measurement starts when detection is enabled; it includes positioning
time. Photo size and GPS timing are displayed for actual personal observations.
- Windows image picking preserves original bytes; Android optionally resizes to max 1600px
and stores JPEG quality 80 when smaller. These are initial implementation settings,
not a substitute for D1–D8 personal measured decisions.
- A cancelled in-flight import may have committed on the server. The row is marked Verify;
query the API before retry. No automatic retry of uncertain write requests.
- Printer-ready high-contrast label is displayed; OS print integration is not implemented.
- Android/Windows MAUI runtime builds and live endpoint behavior must still be verified on
the development machine; source inspection is not a successful device test.

## Windows still-image scanning enhancement

The Windows scanner accepts PNG, JPG, JPEG and BMP files chosen with FilePicker. It uses Windows bitmap decoding to read BGRA pixels and the existing ZXing decoder for QR and Code 128, then reuses ScannerModel.Accept for lookup, unknown-shipment creation and bag duplicate/limit checks. No live webcam support or new package is claimed. The image is not stored by the app. A file limit of 25 MB and pixel limit of 24 MP bound decoding memory; corrupt or unreadable images show a message and manual entry remains available. Device validation of this enhancement is separate from the prior manual-entry and label evidence.
