# Weeks 7–8 · Branch app evidence

The repository contains 32 Windows and two physical Android captures. The trainer accepted one Android screenshot with the remaining evidence on Windows. The phone used the live development API over USB with ADB reverse. The Windows VM and personal laptop used separate local databases.

## Screens by theme

| Windows screen | Light | Dark |
| --- | --- | --- |
| Sign in | [Light](win-login-light.png) | [Dark](win-login-dark.png) |
| Dashboard | [Light](win-dashboard-light.png) | [Dark](win-dashboard-dark.png) |
| Shipments | [Light](win-list-light.png) | [Dark](win-list-dark.png) |
| Overview | [Light](win-overview-light.png) | [Dark](win-overview-dark.png) |
| Scan history | [Light](win-history-light.png) | [Dark](win-history-dark.png) |
| New shipment | [New shipment form](win-new-form-light.png) | [Dark](win-new-dark.png) |
| Edit shipment | [Light](win-edit-light.png) | [Dark](win-edit-dark.png) |
| Settings | [Light](win-settings-light.png) | [Dark](win-settings-dark.png) |

**Physical Android** · [Light](android-shipments-light.jpg) · [Dark](android-shipments-dark.jpg). Both show the two-row shipment list, filters, weights, badges and navigation. These captures establish list rendering on the device. They do not independently demonstrate every Android operation.

## Windows walkthrough

| Check | Evidence |
| --- | --- |
| Signed-in user and four routes | [Shell flyout](win-flyout.png) |
| Paging across 14 results | [Page 1](win-shipment-page1.png) shows Next enabled. [Page 2](win-shipment-page2.png) shows the final four shipments with Previous enabled. |
| Courier status changes | [LabCity results](win-status-badges.png) show APX-78000001 as PickedUp and APX-78000002 as InTransit alongside Created shipments. Compare their initial states on page 1 above. |
| Empty filtered list | [Empty view](win-empty.png) |
| Create APX-12345678 | [List after creation](win-new-light.png) shows Mayur Demo and three results |
| Edit the test shipment | [Form](win-editscreen-light.png) · [Status and delete actions](win-edit-actions-light.png) · [Refreshed list](win-edit-success.png) shows Mayur Demo Updated |
| Confirm deletion | [Prompt](win-confirm.png) · [Refreshed list](win-delete-success.png) shows two remaining shipments |
| 400 validation | [Weight field](win-400.png) shows the allowed range |
| 401 session expiry | [Return to sign-in](win-expired.png) |
| 403 permission refusal | [Courier delete refused](win-403.png) |
| 409 conflict | [Duplicate tracking number](win-409.png) |
| Network failure | [Dashboard with Retry](win-retry.png). The tester reported successful recovery after restarting the API and pressing Retry. |

## Review guide

| Part | Marks | Implementation |
| --- | ---: | --- |
| Architecture | 20 | [Project](../../ApexPost.Branch/ApexPost.Branch.csproj) and [platforms](../../ApexPost.Branch/Platforms) |
| XAML | 25 | [Styles](../../ApexPost.Branch/Resources/Styles/Branch.xaml) and [markup extension](../../ApexPost.Branch/Controls/Helpers.cs) |
| Layout | 25 | [Views](../../ApexPost.Branch/Views) and [layout rationale](../../MAUI-DESIGN.md) |
| Controls | 30 | [Handlers](../../ApexPost.Branch/MauiProgram.cs) and [controls](../../ApexPost.Branch/Controls) |
| MVVM | 40 | [ViewModels](../../ApexPost.Branch/ViewModels) and [commands](../../ApexPost.Branch/ViewModels/Commands.cs) |
| Navigation | 25 | [Shell](../../ApexPost.Branch/AppShell.xaml) and [bottom bar](../../ApexPost.Branch/Controls/BottomBar.xaml) |
| API | 25 | [Services](../../ApexPost.Branch/Services) and [typed sign-in](../../ApexPost.Client/ApexPostClient.Session.cs) |
| Documentation | 10 | [Setup and AI disclosure](../../README.md) and [design](../../MAUI-DESIGN.md) |

The marks above are rubric weights. To reproduce the paging check, run [Add-PagingSamples.ps1](../../scripts/week7-8/Add-PagingSamples.ps1) against the local HTTPS development API. It adds up to 12 fictional LabCity shipments. The unfiltered captures include two existing records. The paging and badge captures predate the final spacing adjustment beneath the list.
