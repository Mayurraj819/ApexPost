# ApexPost Branch design

## Project and rendering

ApexPost.Branch is a .NET 10 single project with Android and unpackaged Windows targets. Its only project reference is ApexPost.Client. Platforms contains the two native launch paths, manifests and Android network policy. Resources holds vector assets and the shared style dictionary. Typography uses platform system fonts. The MauiFont wildcard allows adding licensed fonts later.

An Entry in XAML describes a virtual control. MAUI creates its EntryHandler and the handler creates a native Android EditText derivative or WinUI TextBox. Mappers copy virtual properties to the native control. Native text changes update Entry.Text and the two-way binding updates the model. MauiProgram appends Entry padding on Android and rounded corners on Windows. The Button mapper preserves Android casing and sets a Windows border. Shared styles vary page padding and button radius by platform.

XamlC stays at the SDK defaults. Release compilation translates XAML into intermediate language and catches structural errors during build. Runtime binding paths still require verification. Each page has a named root, a partial class and constructor-injected BindingContext. StaticResource resolves stable styles and colours. DynamicResource re-evaluates the runtime palette when Settings changes it. ActionButton is the base for secondary and implicit button styles. RequiredExtension adds an asterisk. BadgeColor maps enum values, StringFormat formats weights and scan times, x:Static reads the endpoint, OnIdiom adjusts headings and OnPlatform changes spacing.

## Responsibility and navigation

```mermaid
flowchart TD
  V[View] -->|Bindings and commands| VM[Screen ViewModel]
  VM --> S[IShipmentDataService]
  S --> A[ApiShipmentDataService]
  S --> M[InMemoryShipmentDataService]
  A --> C[ApexPost.Client]
  C --> API[ApexPost API]
```

App owns one service. Generated DTOs are the models. ObservableObject raises property changes and ObservableCollection reports list updates. RelayCommand checks CanExecute. AsyncRelayCommand adds a running guard. Screen disables competing operations and handles API errors, retries and 401 root replacement. LoadOnShow invokes the load command on appearance. The password is cleared on success and the bearer header is cleared on logout. No persistent cache is used.

```mermaid
flowchart TD
  L[Sign in] -->|Replace root| S[AppShell]
  S -->|Flyout| D[Dashboard]
  S -->|Flyout| B[Shipments]
  S -->|Flyout| N[New shipment]
  S -->|Flyout| P[Settings]
  B -->|Push| R[Details]
  R -->|Switch content| H[Overview or scans]
  R -->|Push| E[Edit]
  E -->|Pop to root| B
  N -->|Absolute route| B
  P -->|Sign out| L
  S -->|Expired session| L
```

The bottom ContentView uses ActiveRoute and absolute routes //dashboard, //shipments and //settings. The flyout also exposes //new. Selecting the active bottom route does nothing. Details receives a model built from the tapped row. Editing receives the refreshed shipment. Back to shipments pops the details page. Cancel on edit pops one page. Save or delete returns to the list and its appearance reloads data.

## Screen decisions

In the table, S means /api/v2/shipments and T means S/{trackingNumber}.

| Screen | Layout and rationale | API |
| --- | --- | --- |
| Sign in | A narrow vertical stack keeps credentials together and scrolls above the keyboard | POST /api/v2/auth/login |
| Dashboard | A two-column Grid aligns four totals, with actions below | GET S unfiltered and filtered by InTransit, Delivered and Failed |
| Shipments | Grid reserves the list height, FlexLayout wraps filters, AbsoluteLayout floats New over CollectionView with footer clearance | GET S with exact city, status, page and pageSize |
| Details | A Grid fixes the switch above a scrolling overview or an independent history CollectionView. A horizontal stack groups actions | GET T and GET T/scans |
| New | ScrollView keeps required fields reachable on small screens. A Grid aligns Save and Cancel | POST S |
| Edit | The shared form separates status and confirmed deletion from editable details | PUT T, PATCH T/status, DELETE T |
| Settings | A Grid pairs the theme label and switch. The bottom bar stays outside scrolling content | Local theme and sign-out |

## Contract gaps on master

- LoginAsync sends only username and password. The API verifies ASP.NET Core Identity password hashes from local configuration, rejects extra fields and assigns the role from the account. ADMIN-DEMO maps to Admin and COURIER-01 maps to Courier. The JWT uses a separate signing key, carries sub, courierId and role, and expires after 15 minutes. The login route stays outside the generated shipment contract. No role picker or development token route remains. Invalid credentials return 401, protected 401 clears the session and rate limiting returns 429.
- ShipmentV2 exposes neither a creation timestamp nor a date filter. TotalCount is across all dates. A scan date cannot establish the booking date.
- The write DTOs omit branch and creation status. City is the destination. There is no branch picker or invented branch assignment. The server sets initial status. Only edit offers a separate status picker. The API checks Courier for PATCH and Admin for DELETE. The app displays refusals.
- Exact-city filtering is the available list search. In-memory mode is for UI practice only. It implements the same shapes without replicating server validation or authorization.
- Android Debug uses 10.0.2.2:5278 on the emulator and 127.0.0.1:5278 on physical devices with adb reverse over USB. Local HTTP login requires an explicit loopback-only Development opt-in. Release needs a trusted HTTPS deployment.
