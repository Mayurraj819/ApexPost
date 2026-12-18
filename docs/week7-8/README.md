# Live evidence checklist

All captures are pending. Use ApiShipmentDataService and fictional records. The trainer allowed one Android screenshot. Complete the remaining evidence on Windows. Run the live flows on both platforms. This exception concerns screenshot count only.

## Windows

Save each of these views twice with suffixes -light.png and -dark.png. Switch theme in Settings, then sign out to capture the dark login screen. Keep the same app process open. Never include a key, token, real phone number or private customer data.

| Filename stem | Show |
| --- | --- |
| win-login | Blank masked sign-in form |
| win-dashboard | Current totals and actions |
| win-list | City, status, badges and paging |
| win-overview | Tracking and recipient fields |
| win-history | Existing shipment with at least one real scan |
| win-new | Completed new shipment form |
| win-edit | Edit form with status picker |
| win-settings | Theme and API address |

Use an unused APX- followed by eight digits, Sample Recipient, 9000000000, 12 Sample Road, Pune and 2.50 kg. Verify Save enables only when complete. Save once, reopen, edit address and check the refreshed result. Keep a Created shipment for the delete checks.

| Additional file | Reproduction |
| --- | --- |
| win-400.png | Submit 71 kg with otherwise valid fields. Capture the WeightKg validation message. |
| win-409.png | Reuse an existing tracking number on New with valid details. Capture the conflict. |
| win-403.png | Sign in as Courier and confirm Delete on the disposable Created row. Capture refusal and verify the row remains. |
| win-expired.png | Leave the session open past the 15-minute token lifetime plus clock tolerance, then refresh. Capture Session expired. |
| win-confirm.png | As Admin open Delete and cancel first. Verify the row remains. Confirm on a second attempt and check the refreshed list. |
| win-retry.png | Stop the API and refresh. Restart the same profile and retry. |
| win-empty.png | Search for a city with no matches. Clear the search and tap All. |
| win-flyout.png | Open the flyout to show the fictional user and four routes. |

Also check Previous and Next with more than ten records, repeat taps, Courier status update on another test shipment, active route suppression and a stale details refresh after deletion from a second session.

## Android

Save android-shipments.png from the emulator showing the populated live list with the Android system bar, badges and floating action. Exercise sign-in, search, details, create, edit, delete and sign-out as well. Record actual outcomes here.

## Submission

Review git status, stage only sanitized screenshots and your notes, and commit to week7-8-maui. Include your own changes in the AI disclosure. Check both builds and evidence in the pull request before merging to master.
