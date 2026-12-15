# Week 6 admin panel

The Admin project uses Blazor static server rendering for authenticated data requests and form posts. Scan history uses an interactive server component to change display order. The project depends on the API through a small typed HTTP adapter for v2 shipments and the admin session endpoint. This keeps the Admin project independent of EF Core, SQL Server and shipment-domain objects. It also keeps ProblemDetails translations in one place. The generated Week 4 client remains available to its existing callers.

| Feature | Code entry point | Service and destination | Visual Studio check |
|---|---|---|---|
| Sign in | `Components/Pages/Login.razor` | `AdminApi.VerifyAsync` calls `GET /api/admin/session`. JWT bearer authentication validates signature, expiry and role. The Admin app stores the verified token in a Data Protection-protected, Secure, HttpOnly cookie that expires with the token. | Open the Admin URL with no session and observe the login redirect. Use a local Admin JWT to sign in. Put a breakpoint in `SignInAsync`, then in the API endpoint. |
| List and read | `Shipments.razor` and `ShipmentEditor.razor` | `AdminApi.ListAsync` and `GetAsync` call v2 shipments. `ShipmentsV2Controller` calls `IShipmentApiService`. `ShipmentApiService` reads tracked shipments via EF Core. | Open the list, then click a tracking number and inspect the two GET requests. |
| Create and update | `ShipmentEditor.SaveAsync` | `AdminApi.SaveAsync` posts or puts to the API. The service saves the validated shipment through the unit of work. | Create a fictional shipment with a valid 12-character tracking number, reopen it, change the city and save. Try a duplicate number to see the API conflict. |
| Delete | `ShipmentEditor.DeleteAsync` | The API admits the Admin role, the domain checks Created status, and EF saves the deletion. | Expand Delete shipment, confirm deletion and check that the list no longer shows the shipment. |
| Scan history | `ShipmentEditor.OnParametersSetAsync` and `ScanHistory.razor` | The API reads the scan records for the selected shipment. The component reverses displayed order locally. | Open a shipment with prior courier scans and use the sort toggle. |
| Expiry and logout | Admin cookie middleware and authenticated page handlers | Cookie expires at the JWT expiry. API HTTP 401 clears the session and redirects back to login. POST Sign out clears the protected cookie. | Try a Courier or expired JWT, then verify sign-out and revisit the protected URL. |

The API separately reserves status changes and scan uploads for couriers. The partner route is a read-only API-key contract. The Admin panel exposes shipment CRUD and scan read access using the Admin JWT.
