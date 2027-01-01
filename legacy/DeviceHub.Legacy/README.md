# DeviceHub.Legacy — Xamarin.Forms 5 sample (source for the .NET MAUI migration lab)

A deliberately small, **fictional** Xamarin.Forms 5 app used as the starting point for the
Week 10 migration exercise (Xamarin.Forms → .NET MAUI 10). No network, no database, no secrets.

## What the app does

* **Devices page** — list of company devices (ListView), pull to refresh, tap for details.
* **Add device page** — form with validation; saving returns to the list, which updates via MessagingCenter.
* Footer shows platform, OS version, device model (platform service) and launch count.

## Solution structure

```
DeviceHub.Legacy.sln
├── DeviceHub.Legacy/                 .NET Standard 2.0 shared project (SDK-style)
│   ├── App.xaml / App.xaml.cs        resources, DependencyService.Register, MainPage, Properties
│   ├── Models/DeviceItem.cs
│   ├── Services/                     IDeviceStore, DeviceStore (in-memory), IPlatformInfoService
│   ├── Controls/BorderlessEntry.cs   custom control (renderer on Android)
│   ├── Converters/StatusToColorConverter.cs
│   ├── ViewModels/                   BaseViewModel, DeviceListViewModel, AddDeviceViewModel
│   └── Views/                        DeviceListPage, AddDevicePage
└── DeviceHub.Legacy.Android/         Xamarin.Android head (old-style .csproj)
    ├── MainActivity.cs               Forms.Init + Essentials Platform.Init
    ├── Renderers/BorderlessEntryRenderer.cs
    ├── Services/PlatformInfoService.cs   [assembly: Dependency]
    ├── Properties/AndroidManifest.xml
    └── Resources/values/             styles.xml, colors.xml
```

## Opening and running it

* Xamarin support ended on 1 May 2024. **Visual Studio 2026 cannot build Xamarin projects.**
* To run it you need **Visual Studio 2022** with the *Mobile development with .NET* (Xamarin) workload
  still installed, plus an Android SDK for API 33. Set `DeviceHub.Legacy.Android` as the startup project.
* You do **not** need to build it to do the migration: the manual migration path (new MAUI project +
  move code) only needs the source files.

## Migration points to find (search for `MIGRATION POINT` in the code)

| # | Xamarin.Forms pattern | Where | .NET MAUI 10 target |
|---|---|---|---|
| 1 | Old-style Xamarin.Android `.csproj`, separate shared + Android projects | `*.csproj` | Single SDK-style project, `net10.0-android` |
| 2 | `xmlns="http://xamarin.com/schemas/2014/forms"`, `using Xamarin.Forms` | all XAML / C# | `http://schemas.microsoft.com/dotnet/2021/maui`, implicit usings |
| 3 | `Forms.Init` / `Platform.Init` in `MainActivity` | Android | `MauiProgram.CreateMauiApp()`, empty `MainActivity : MauiAppCompatActivity` |
| 4 | `MainPage = new NavigationPage(...)` | `App.xaml.cs` | `CreateWindow(...)` (+ optional AppShell) |
| 5 | `DependencyService.Register` / `.Get<T>()` / `[assembly: Dependency]` | App, ViewModels, Android service | `builder.Services` + constructor injection |
| 6 | `MessagingCenter.Subscribe` / `Send` | ViewModels | `WeakReferenceMessenger` (CommunityToolkit.Mvvm) |
| 7 | Custom renderer `BorderlessEntryRenderer` | Android | `EntryHandler.Mapper.AppendToMapping` |
| 8 | `ListView` + `ViewCell`, `ItemTapped` | DeviceListPage | `CollectionView` + `SelectionChangedCommand` |
| 9 | `Frame` | both pages | `Border` with `StrokeShape` |
| 10 | `StackLayout` + `FillAndExpand` | both pages | `Grid` with `*` rows / `VerticalStackLayout` |
| 11 | `Device.BeginInvokeOnMainThread`, `Device.RuntimePlatform` | DeviceListViewModel | `MainThread` / `Dispatcher`, `DeviceInfo.Platform` |
| 12 | `Color.FromHex`, `Color.Default` | App, converter | `Color.FromArgb`, `null` |
| 13 | `Application.Current.Properties` | App, DeviceListViewModel | `Preferences` |
| 14 | `Xamarin.Essentials.Preferences` | AddDeviceViewModel | `Microsoft.Maui.Storage.Preferences` (same API) |
| 15 | `DisplayAlert`, `Application.Current.MainPage.Navigation` | ViewModels | `DisplayAlertAsync`, Shell navigation / navigation service |
| 16 | Hand-written `INotifyPropertyChanged`, `new Command(...)` | ViewModels | `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` |
| 17 | ViewModels created with `new` in code-behind | Views | Pages and ViewModels registered in DI |
| 18 | Android package `com.example.devicehub.legacy`, versionCode 1 | AndroidManifest | Keep as `ApplicationId`; `ApplicationVersion` ≥ 2 |

All names, devices and sites are fictional sample data.
