# Week 10 migration assessment — supplied DeviceHub legacy source

## Source and scope (assessment before conversion)

The participant confirmed use of `DeviceHub.Legacy_XamarinForms_Sample.zip`. SHA-256: `87dfaab7e74dadb29be9cab02c85216de7e5fdbea351f39c7a0df6b7199c4eaf`. The extracted source is preserved at `legacy/DeviceHub.Legacy/` (Git normalizes CRLF text). This is the actual trainer-style DeviceHub sample, **not** a previously existing Courier delivery feature. It contains four fictional devices, list/add/detail-alert behavior, two interfaces, and a custom renderer. The brief describes six deliveries, details and three platform services that are absent here. The manual conversion will preserve the supplied device feature and add an explicitly new Courier deliveries feature to satisfy the functional brief. No trainer approval beyond the participant's confirmation is claimed. The prior-week root `ApexPost.Courier` is separate and remains intact.

## D-1 Inventory

All paths below are relative to `legacy/DeviceHub.Legacy/`. The legacy Xamarin SDK is not required to read or assess this source.

| Project | Target | Format |
|---|---|---|
| DeviceHub.Legacy/DeviceHub.Legacy.csproj | netstandard2.0 | SDK-style Microsoft.NET.Sdk shared library |
| DeviceHub.Legacy.Android/DeviceHub.Legacy.Android.csproj | Xamarin.Android v13.0 (API 33) | legacy ToolsVersion 15.0 with Xamarin Android targets, project references and explicit Compile items |

Commands run from the repository root (the imported files were staged when inspected; remove `--cached` to inspect the checked-out baseline):

| Inventory item | Command | Count |
|---|---|---:|
| Pages | `git ls-files 'legacy/**/Views/*.xaml'` | 2 |
| View model classes including base | `git ls-files 'legacy/**/ViewModels/*.cs'` | 3 (2 concrete + 1 base) |
| Actual DependencyService.Get | `git grep --cached -nE '^[[:space:]]*[[:alnum:]_]+ = DependencyService\\.Get' -- 'legacy/**/*.cs'` | 3 |
| Actual DependencyService.Register | `git grep --cached -nE '^[[:space:]]*DependencyService\\.Register' -- 'legacy/**/*.cs'` | 1 |
| Assembly registration | `git grep --cached -nE '^\\[assembly: Xamarin\\.Forms\\.Dependency' -- 'legacy/**/*.cs'` | 1 |
| Actual MessagingCenter calls | `git grep --cached -nE '^[[:space:]]*MessagingCenter\\.(Send|Subscribe|Unsubscribe)' -- 'legacy/**/*.cs'` | 2 (1 Send, 1 Subscribe, 0 Unsubscribe) |

There are 4 executable DependencyService calls, plus the assembly attribute. Comments are excluded. Android has one platform interface implementation and one custom renderer. The device store seeds four in-memory rows; there is no embedded delivery JSON or API/login.

## D-2 Dependency audit

`git grep --cached -n 'PackageReference' -- 'legacy/**/*.csproj'` gives both packages twice (shared and Android project).

| Actual direct package (both projects) | Version | MAUI status | Risk and reason |
|---|---|---|---|
| Xamarin.Forms | 5.0.0.2662 | Replace with Microsoft.Maui.Controls from MAUI 10 workload | High — XAML and control APIs changed; ListView, Frame, renderer, activity bootstrap |
| Xamarin.Essentials | 1.8.1 | Built in: Microsoft.Maui.ApplicationModel, Devices, Storage, ApplicationModel.DataTransfer | Medium — platform startup and preferences/DeviceInfo access change |

The lab also names Xamarin.CommunityToolkit, Newtonsoft.Json and Acr.UserDialogs; **none is present in this ZIP**, so there are no measured package errors for them. In the new Courier feature, MAUI display alerts and CommunityToolkit.Maui 13.0.0 toast replace dialog patterns, CommunityToolkit.Mvvm 8.4.0 handles observable properties and messaging, and System.Text.Json loads delivery data. No third-party JSON or dialog package is added. The MAUI Android framework can transitively reference modern AndroidX bindings named Xamarin.AndroidX; these are not legacy Xamarin.Forms or Xamarin.Essentials runtime packages.

## D-3 Concrete breaking changes

Counts below are actual executable uses or XAML elements/attributes, not comments. Locate with `git grep -nE` using the listed patterns under `legacy/`.

| Pattern and relative file(s) | Occurrences | MAUI replacement | Expected handling |
|---|---:|---|---|
| Old project format — Android .csproj:2,22,79 | 1 project | SDK-style MAUI single-project, net10.0-android | UA may alter format; manual structure |
| Legacy XAML XMLNS — App.xaml:2, both Views/*.xaml:2 | 3 | 2021/maui XMLNS | UA likely |
| MainPage setter — App.xaml.cs:20 | 1 | CreateWindow with Shell | Manual |
| DependencyService — App.xaml.cs:17, AddDeviceViewModel.cs:34, DeviceListViewModel.cs:35–36, Android Services/PlatformInfoService.cs:5 | 4 calls + 1 attribute | IServiceCollection and constructor injection | Manual |
| MessagingCenter — AddDeviceViewModel.cs:71, DeviceListViewModel.cs:51 | 2 | WeakReferenceMessenger with lifecycle unregister | Manual |
| Device.BeginInvokeOnMainThread — DeviceListViewModel.cs:54 | 1 | MainThread.BeginInvokeOnMainThread | Manual |
| Device.RuntimePlatform — DeviceListViewModel.cs:79 | 1 | DeviceInfo.Current.Platform | Manual |
| Color.FromHex — App.xaml.cs:22, Converters/StatusToColorConverter.cs:13–15 | 4 | Color.FromArgb | UA may update namespaces; manual API |
| Frame — Views/AddDevicePage.xaml:14, DeviceListPage.xaml:31 | 2 | Border / RoundRectangle | Manual |
| ListView / ViewCell — Views/DeviceListPage.xaml:19,28 and code-behind:23 | 1 list, 1 cell, 1 cast | RefreshView + CollectionView, selection | Manual |
| FillAndExpand — Views/DeviceListPage.xaml:25,35 | 2 attributes | Grid star rows/columns | Manual |
| Application.Current.Properties / Properties — App.xaml.cs:32–34, DeviceListViewModel.cs:73–74 | 5 accesses | Preferences | Manual |
| Xamarin.Essentials.Preferences — AddDeviceViewModel.cs:37,68 | 2 | MAUI Preferences | UA namespace; verify |
| Application.Current.MainPage — AddDeviceViewModel.cs:73, DeviceListViewModel.cs:40,44 | 3 | Injected navigation, Shell and DisplayAlertAsync | Manual |
| Page creates ViewModel — Views/AddDevicePage.xaml.cs:13, DeviceListPage.xaml.cs:17 | 2 | Constructor-injected VMs | Manual |
| Forms.Init / Essentials.Platform.Init — Android/MainActivity.cs:22–23 | 2 | MauiApplication / MauiAppCompatActivity | UA may migrate bootstrap |
| Renderer — Android/Renderers/BorderlessEntryRenderer.cs (one class) | 1 | Plain Entry; renderer/handler conversion is out of scope in the brief | Manual |
| Color.Default — Converters/StatusToColorConverter.cs:16 | 1 | explicit fallback color | Manual |

`Device.StartTimer` and `RelativeLayout` are absent (0 occurrences by grep). If present, use IDispatcher timer and Grid respectively. It would be incorrect to claim they were migrated from this archive.

## D-4 Framework mapping

| Xamarin.Forms | .NET MAUI |
|---|---|
| http://xamarin.com/schemas/2014/forms | http://schemas.microsoft.com/dotnet/2021/maui |
| Xamarin.Forms | Microsoft.Maui.Controls; Microsoft.Maui.Graphics and implicit usings |
| Xamarin.Forms.Xaml | Microsoft.Maui.Controls.Xaml |
| Xamarin.Essentials | Microsoft.Maui namespaces for Preferences, MainThread, DeviceInfo, Share |
| DependencyService | IServiceCollection / constructor injection |
| MessagingCenter | CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger / IMessenger |
| Shared .NET Standard + Android head (two actual projects; brief also mentions three) | One SDK-style project with Platforms/Android and Platforms/Windows |
| FormsAppCompatActivity | MauiAppCompatActivity, MauiApplication and MauiProgram |

The baseline must remain unchanged. UA results and the manual comparison will be appended after the actual run; no outputs or elapsed times are predicted.

## E-1 to E-3: actual Upgrade Assistant result

Automated branch: [week10-ua-automated](https://github.com/Mayurraj819/ApexPost/tree/week10-ua-automated). Its source starts from the preserved input commit. It contains actual unchanged tool results/logs; the manual branch does not edit the legacy input.

The first [Windows run](https://github.com/Mayurraj819/ApexPost/actions/runs/53139917085) installed Upgrade Assistant 1.0.518 (reported version 1.0.518.26217), then attempted the solution using a relative path. It reported `Project path is invalid` and did not modify any source. The original output is also retained as `upgrade-assistant-initial-log.txt`.

The [second Windows run](https://github.com/Mayurraj819/ApexPost/actions/runs/53140476502) used the full absolute solution path and LTS target, then the actual Android csproj with `--targetFramework net10.0-android`. The tool rejected the solution and raised `Microsoft.Build.Exceptions.InvalidProjectFileException` when evaluating the Android project because the Xamarin.Android targets were missing. The CLI returned exit code 0 even though it printed those errors; this was not treated as successful conversion. The legacy source diff/stat are empty (0 modified files) because the tool stopped before it could write project/source changes. There were no package, project-format, TFM, C# namespace or XAML namespace modifications by the tool. The untouched result and logs are preserved as a single result commit per attempt, including [the final result](https://github.com/Mayurraj819/ApexPost/commit/47e45f8).

Actual files (copied from the automated branch, not reconstructed):

- [upgrade-assistant-log.txt](docs/week10/upgrade-assistant-log.txt) — retry, full console output
- [upgrade-assistant-diff-stat.txt](docs/week10/upgrade-assistant-diff-stat.txt) and [upgrade-assistant-diff.txt](docs/week10/upgrade-assistant-diff.txt) — empty as no source changes
- [build-automated.txt](docs/week10/build-automated.txt)
- [upgrade-assistant-initial-log.txt](docs/week10/upgrade-assistant-initial-log.txt)
- [build-automated-initial.txt](docs/week10/build-automated-initial.txt)

The subsequent `dotnet build legacy/DeviceHub.Legacy/DeviceHub.Legacy.sln` finished with **7 errors, 1 warning** (exit code 1). Both attempts gave the same diagnostic counts; the MSBuild summary, rather than duplicated console lines, is authoritative. Grouping the first 20 (only 7 distinct build errors):

| Code | Count | Meaning |
|---|---:|---|
| MSB4019 | 1 | Legacy Xamarin.Android import not present in .NET 10 SDK. |
| CS8618 | 6 | Five non-nullable DeviceItem properties and the PropertyChanged event are not initialized; repository nullable/warnings-as-errors settings are active. |
| NU1503 (warning) | 1 | Android restore skipped due to missing/invalid legacy targets. |

The .NET SDK and MAUI workloads are installed on the Windows runner, but Xamarin support is no longer installed. The manual route is therefore the completed source conversion.

## E-4: Automated vs manual

Full source project files: [automated shared project](https://github.com/Mayurraj819/ApexPost/blob/week10-ua-automated/legacy/DeviceHub.Legacy/DeviceHub.Legacy/DeviceHub.Legacy.csproj), [automated Android project](https://github.com/Mayurraj819/ApexPost/blob/week10-ua-automated/legacy/DeviceHub.Legacy/DeviceHub.Legacy.Android/DeviceHub.Legacy.Android.csproj), [manual project](migration/ApexPost.Courier/ApexPost.Courier.csproj).

| Automated/shared and head as left by tool | Manual single project |
|---|---|
| `<Project Sdk="Microsoft.NET.Sdk">` (shared); classic ToolsVersion 15.0 Android | `<Project Sdk="Microsoft.NET.Sdk">` |
| `<TargetFramework>netstandard2.0</TargetFramework>` + `<TargetFrameworkVersion>v13.0</TargetFrameworkVersion>` | `<TargetFrameworks>net10.0-android;net10.0-windows10.0.19041.0</TargetFrameworks>` |
| `<OutputType>Library</OutputType>` in Android head, explicit legacy Xamarin targets import | `<OutputType>Exe</OutputType>`, `<UseMaui>true</UseMaui>`, `<SingleProject>true</SingleProject>` |
| Xamarin.Forms 5.0.0.2662, Xamarin.Essentials 1.8.1 | Microsoft.Maui.Controls workload version, CommunityToolkit.Maui 13.0.0, CommunityToolkit.Mvvm 8.4.0 |
| AndroidManifest package and version code 1, version 1.0 | `ApplicationId=com.example.devicehub.legacy`, ApplicationVersion=2, ApplicationDisplayVersion=2.0 |
| Separate Android resources and explicit Compile items | MauiIcon, MauiSplashScreen, MauiFont, MauiImage patterns and SDK default source inclusion, Platforms/Android and Platforms/Windows |
| No delivery JSON | EmbeddedResource deliveries.json, six newly authored fictional deliveries |

The single project uses the confirmed source's package identity to represent an upgrade, not the unrelated root Courier app's identity. The original sample contained no font asset; the MauiFont wildcard supports future fonts without inventing an unused asset. The migrated app reuses ApexPost branding. Continued with the manual conversion because the actual automated tool stopped.

## E-5 and F: migrated source checks and behavior

- `git grep -n 'Xamarin\.' -- 'migration/**/*.cs' 'migration/**/*.csproj'` produces no matches (exit 1).
- `git grep -nE 'using Xamarin\.|DependencyService\.(Get|Register)|\[assembly: (Xamarin\.Forms\.)?Dependency' -- 'migration/**/*.cs'` produces no matches (exit 1).
- `git grep -nE 'xmlns="http://xamarin.com/schemas/2014/forms"' -- 'migration/**/*.xaml'` produces no matches (exit 1). Shared MAUI XAML uses 2021/maui. The Windows native WinUI bootstrap necessarily retains its native 2006 presentation namespace.
- The unscoped `git grep -n "Xamarin\."` includes the preserved legacy source and documentation describing Xamarin; it should not be interpreted as Xamarin dependencies in the converted source.
- Three new platform services registered in MauiProgram, plus original IPlatformInfoService interface alias: device info wraps DeviceInfo, toast wraps CommunityToolkit.Maui Toast, and file/share service wraps MAUI Share. The actual legacy platform service has been replaced. Services are compiled for Android and Windows using conditional compilation. Source-level direct Xamarin packages are absent.
- The original device feature is migrated: model and store retained, replaced hand-written INPC with ObservableObject, Entry replaces bespoke renderer (out of scope), transformed list and add pages to CollectionView/RefreshView, Border and Grid, Shell navigation, main-thread dispatcher and Preferences. Device details remain an alert. No original renderer was recreated.
- Courier extension: embedded six fictional deliveries, list/refresh, details, mark delivered, share summary. The in-memory singleton preserves delivered state when navigating; app restart resets the fictional delivery list, consistent with the original sample's in-memory store.
- Singleton and transient lifetime rationale: [WEEK10-DESIGN.md](WEEK10-DESIGN.md). Both root list ViewModels unregister weak-messenger recipients in OnDisappearing and reload on return; new detail/add pages use fresh transient ViewModels.

## Automated tests and builds

[Migration workflow](https://github.com/Mayurraj819/ApexPost/actions/runs/53140372895) — the test project links actual migrated model, repository and viewmodel code. Four tests passed; the toast, native Share and navigation calls use fakes to assert the service requests. This is not a physical Android/Windows runtime demonstration or proof that a native share sheet appeared.

| Automated migration verification | Result |
|---|---|
| Manual Android .NET 10 build | 0 warnings, 0 errors ([build-final.txt](docs/week10/build-final.txt)) |
| Manual Windows .NET 10 build | 0 warnings, 0 errors ([build-final-windows.txt](docs/week10/build-final-windows.txt)) |
| Migration tests | 4 passed, 0 failed, 0 skipped ([migration-tests.txt](docs/week10/migration-tests.txt)) |

Verified code: [c9017d1](https://github.com/Mayurraj819/ApexPost/commit/c9017d1357af841cd63b077ae318cd2d8a3f0bfe). The build logs are the respective actual GitHub Actions console step output, with transport timestamps removed. This adds four distinct tests to the previous 216, for 220 passed across the two verified sets. The physical-phone runtime, native share sheet demonstration and personal evidence remain unverified. All tests were AI-assisted; no personal decisions or no-AI declaration are claimed.
