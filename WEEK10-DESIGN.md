# Week 10 — Offline counter, push alerts and migration

Development branch: [week10-offline-push-migration](https://github.com/Mayurraj819/ApexPost/tree/week10-offline-push-migration), based on Week 9 master commit `b246192`.

This is an AI-assisted implementation. Automated API, isolated SQL Server, native Couchbase Lite and MAUI compilation checks are tracked in [automated verification results](docs/week10/AUTOMATED-VERIFICATION.md). Personal SQL Server, real device and Firebase evidence remain necessary. The trainer's separate legacy Courier source has not been supplied; Parts D–F are not claimed.

## Offline flow

```mermaid
flowchart LR
    V[Branch MAUI view / ViewModel] --> S[OfflineShipmentDataService]
    S --> R[IBranchRepository]
    R --> C[(Couchbase Lite)]
    C --> L[Collection change listeners]
    L --> V
    T[Connectivity / resume / Send now] --> S
    S --> H[AuthTokenHandler]
    SS[SecureStorage: token, device ID, payload key] --> H
    SS --> S
    H --> A[Authenticated ApexPost API]
    A --> M[IdempotencyMiddleware / transaction]
    M --> DB[(SQL Server: shipment / intake + idempotency receipt)]
    DB --> M
    M --> S
    S --> N[Notifications collection and banner]
```

- `CouchbaseDatabase` owns named collections: shipments, intakes, outbox, notifications, meta. Indexes cover tracking number and status. Android activation occurs in MainApplication before app DI.
- The repository persists the local optimistic row and encrypted outbox entry in one Couchbase batch. Entries are ordered by creation time, protected by a single process gate, and sent using a stable GUID as `Idempotency-Key`; `X-Device-Id` also accompanies each request.
- The API locks the key/range in SQL Server, commits the successful endpoint mutation and saved first response in one transaction, and replays the response on a repeated identical request. A key reused with a different actor, device or content returns 409. The Week 4 scan endpoint retains its own existing idempotency protocol.
- On error, 400/other permanent 4xx become Failed (apart from 401/409/429); 401 pauses until sign-in, 409 records a conflict, and 429/network/5xx use exponential delay (2, 4, 8 seconds, capped at 5 minutes). Retry has no fixed attempt limit for temporary failures. Server conflict responses include the latest row version, which is shown beside the local version and status. Resending a changed request creates a new logical key.
- Read cache is consulted first. API refreshes shipment pages and details online. Branch Finder uses cached coordinates and refreshes from the new read endpoint. Previously loaded pages are available offline; unseen pages require a connection. Online edits of contact details and deletes are not offline-queued (the required offline operations are create, status and intake). Week 9 local intakes are imported once as existing history, not re-sent to the API.
- Cache retains tracking number, city, weight, status and row version. Recipient name, phone, address and scan history are not cached. Pending create request data must include contact fields; the encrypted payload uses AES-GCM with a random key stored only in SecureStorage. Intake notes, GPS and local photo path remain on device for Week 9 history/reporting; use fictional lab data. No photo is in an API request. If secure-storage keys are lost, encrypted entries cannot be decrypted; the device must not invent or silently re-send payloads.
- A restored, previously signed-in offline session can queue changes while its token is expired; the access token is not sent when expired. The device must sign in again to sync on reconnection. Manual sign-out clears the session but preserves queued work for the same owner.

## Notification flow

```mermaid
flowchart LR
    FC[Firebase Console: notification + data] --> FCM[Firebase Cloud Messaging]
    FCM --> BG[Android notification shade when background / closed]
    FCM --> FG[Plugin callback in foreground]
    BG --> T[Tap / MainActivity.OnNewIntent]
    T --> P[FirebasePushService]
    FG --> P
    P --> N[NotificationService]
    N --> C[(Couchbase notifications: last 50)]
    C --> V[Notifications page and unread count]
    N --> B[4-second foreground banner]
    T --> SH[Shell shipment-details or notifications route]
    B --> SH
    O[Connectivity and outbox events] --> N
```

Firebase is never used by the API. With the approved plugin and an Android notification+data Console message, Android owns background notification delivery; that payload reaches application code on tap, not necessarily immediately when its shade notification appears. Foreground callbacks save messages immediately and suppress the plugin's duplicate local notification. For background/closed notification history, include duplicate title/body custom data and a unique messageId along with trackingNumber; the item is saved when tapped. An untouched background system notification cannot be guaranteed in the Couchbase list before it is tapped. Windows exposes only app-generated notifications and explains Firebase is Android-only.

## Secure storage and OWASP

| OWASP area | Implementation |
|---|---|
| M1 — improper credential usage | `TokenStorageService` stores the access token in SecureStorage and `AuthTokenHandler` reads it per protected request. Week 9 used in-memory auth, so there is no existing Preferences token to migrate; legacy experimental token keys are removed on clearing. The existing API issues only a 15-minute access token; there is no refresh token to persist. No token is printed or returned through the UI except the last six FCM characters and intentional Copy token action. |
| M9 — insecure data storage | Minimized shipment cache, AES-GCM encrypted pending request payloads, app-private intake photos, secrets excluded from Couchbase and Git. `android:allowBackup="false"` already disables the Android automatic backup of secure-storage data and is retained to avoid restoring an unusable encrypted token on another device. |
| M10 — insufficient cryptography | SecureStorage uses platform protection; AES-GCM uses a generated 256-bit key and a new 96-bit random nonce for every payload. No hardcoded cryptographic keys or service account files. HTTPS is required outside the explicitly local USB Debug lab. |

Not all business data is encrypted: Couchbase Community Edition has no database file encryption; the local intake records and notifications are ordinary app-private data. Do not use real customer information during this training exercise.

## Service lifetimes

| Registration | Lifetime | Purpose |
|---|---|---|
| CouchbaseDatabase | Singleton | One native database handle and five collections; disposed with Windows window shutdown and Android process termination where lifecycle permits. Android activity recreation is not process shutdown. |
| IBranchRepository / BranchRepository | Singleton | Owns repository access synchronization and collection operations. |
| TokenStorageService | Singleton | Central secure-storage access and serialization of device/key creation. |
| ApiShipmentDataService | Singleton | Reuses HttpClient and the secure token handler. |
| OfflineShipmentDataService / IShipmentDataService | Singleton (same instance) | One outbox send gate, connectivity subscription, cache orchestration. |
| NotificationService | Singleton | One shared notification list and banner event. |
| FirebasePushService | Singleton | One Android registration and event subscription per app process. |
| Branch pages and screen ViewModels | Existing per-page lifecycle | Retain the existing Week 9 page construction; page-specific listeners are detached on disappearance/unload. |

Courier migration service lifetimes, package decisions and automated/manual analysis must be added **after reviewing the actual legacy repository**. The existing MAUI `ApexPost.Courier` in master is a separate previous-week project and has intentionally not been overwritten.
