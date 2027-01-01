# Personal verification — not yet performed

The screenshots, logs, timings, and recording must be generated from your own device and SQL Server. Do not insert placeholders or fabricated images as evidence.

## Build output required first

- API build; apply migration; run `dotnet test ApexPost.Api.Tests --filter FullyQualifiedName~Week10OfflineTests`.
- Branch Android build with your real local google-services.json; Branch Windows build without Firebase.
- Save the actual console logs under this folder (do not claim a pass until a build succeeds).
- Automated API, isolated SQL Server, Couchbase Lite and MAUI build results are linked in [AUTOMATED-VERIFICATION.md](AUTOMATED-VERIFICATION.md). These are cloud/development tests, not personal device or personal SQL evidence.

## Screenshots and recording

- [ ] pn1-token.png — alerts on, last six token characters, topic switch only
- [ ] pn2-channels.png — both Android notification channels
- [ ] pn3-shade.png — background/closed Console message
- [ ] pn3-opened.png — shipment opened by tapping
- [ ] pn4-banner.png — foreground four-second banner
- [ ] pn5-list.png — notifications with read and unread items and unread count
- [ ] pn6-sent.png — changes sent after reconnecting
- [ ] pn6-conflict.png — conflict notification
- [ ] of3-offline.png — status bar airplane icon and Waiting to send (5)
- [ ] of3-restarted.png — same count after reopening
- [ ] of4-sent.png — connection restored and outbox zero
- [ ] of5-sqlserver.png — five distinct rows, keys and device ID; use verify-once.sql
- [ ] of6-conflict.png — local and server versions
- [ ] windows-notifications.png — Windows Notifications page and Settings explanation
- [ ] console-send.png — Console project and matching non-secret message, never full token
- [ ] recording.mp4 — a single 60–90-second recording: airplane on, intake save, airplane off, zero outbox and sent banner, Console message, tap to shipment detail

## Measurements for your own DECISIONS-W10.md

Write the final decisions yourself, in your own words, using real measurements only:

| Decision | Record |
|---|---|
| D1 | Three measured sends each in foreground, background and closed (9 deliveries; seconds), your tested message type and foreground behavior |
| D2 | Actual Android permission prompt behavior after one and two refusals |
| D3 | OS app storage size with 0, 20 and 100 cached shipments; privacy choice and retention |
| D4 | One real conflict test, original/local/server versions and choice |
| D5 | Three measured runs of 10 queued entries after reconnect; retry choices |
| D6 | Actual automated build errors and time spent on both migration paths |
| D7 | Actual package audit and build errors |
| D8 | Actual DI registrations and why you selected them |

For each, include options you considered, measurements, your choice, trade-off, and what you would change. The implementation was AI-assisted; do not sign or submit a false no-AI declaration. Check with the trainer for the permitted submission approach.

## Courier migration

The trainer repository `apexpost-courier-legacy` is required. It was not found among accessible repositories. No migration inventory, logs, conversion measurements, or UA branch are asserted. Preserve existing Week 4 Courier MAUI project and use a separate directory for the actual migrated supplied project if necessary.
