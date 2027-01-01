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
