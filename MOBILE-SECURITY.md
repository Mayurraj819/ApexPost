# Week 6 mobile security

`ApexPost.Courier/CourierBootstrap.cs` implements the app's token store with MAUI SecureStorage. `CourierSession.cs` restores and validates the token against the API and clears local credentials on sign-out. Keep test tokens short-lived and store their issuer signing key only on the API. Keep HTTPS certificate validation enabled. Use a localhost development certificate for the Windows API and the existing mobile development networking setup when using an emulator.

The offline model persists tracking ID, scan location, courier ID and notes in the application-local Couchbase Lite store. This lab uses fictional records. The database is not encrypted by the application and free-text notes can contain sensitive data if real users enter it. That is a production data-protection gap. Apply a lifecycle for pending records and use encrypted local storage with platform-protected keys before introducing real personal data.

In Visual Studio, verify sign-in, close and reopen the app, and verify that SecureStorage restores the session. Sign out and reopen again. Confirm the sign-in view appears. Inspect the offline scan record shape with fictional data, and confirm it contains no access token. Device execution evidence is pending.
