# Week 9 measurements for DECISIONS.md

Use one typed section for each decision. Record the options you considered, the
evidence you observed, your choice, its trade-off and one future improvement.
Link to the screenshots and identify the device, theme and test conditions.
Keep coordinates and credentials out of the final evidence.

| Decision | What to collect | Evidence already available |
| --- | --- | --- |
| D1 barcode scanning | Scan a printed label and the laptop display. Record the displayed elapsed milliseconds for three distinct attempts and note format, surface and any failure. Record the Windows manual lookup separately. Move the target out of frame between attempts so duplicate reads cannot replace the timing. | Both QR and Code128 were read on the Realme. The [laptop label report](../../evidence/branch-label-windows.md) documents the Windows barcode images. |
| D2 photo size | Photograph the same parcel under similar conditions with Reduce size off and on. Record original and stored byte counts for each attempt. Compare legibility of the same small text. Calculate percentage saved as `100 × (original − stored) / original`. | [Reduce size on](uc2-android-retake-before.png) stored 119,166 of 3,431,574 bytes, saving 96.53%. [Reduce size off](uc2-android-retake-after.png) stored all 3,470,172 bytes. These were separate captures. Inspect the label in both screenshots and record your observation. |
| D3 location accuracy | Run Medium and High three times each indoors, then repeat outdoors. Record elapsed ms, reported accuracy in metres and any timeout for all 12 attempts. Compare the middle result in each set of three and note if a fix appears cached. | Two individual High results are recorded in the [evidence checklist](README.md). Use your own 12 readings for the comparison. |
| D4 permissions | Record what happens on first denial, repeated denial, and after allowing access through settings. Cover camera and location. Record disabled device location separately from permission denial. | [Camera fallback](uc1-android-light-camera-denied.png) and [location disabled](uc2-android-dark-location-disabled.png). |
| D5 CSV import | Record valid and invalid counts, actual HTTP responses and the state of rows after cancellation. Verify any in-flight row before retrying. | [Preview](uc5-android-preview.png), [real HTTP 409 and six creates](uc5-android-import-http409.png), [cancelled run](uc5-android-import-cancelled.png). |
| D6 navigation | Trace the tracking number from scan to details, verification scan back to intake, and the in-memory bag into its summary. Record what the Back action shows and what survives restart. | [Prefilled create](uc1-android-dark-unknown-prefilled.png), [bag summary](uc3-android-light-closed-summary.png), and [restart findings](README.md). |
| D7 dispatch bag | Compare default limit 20 with edited limit 5, and record outcomes for a duplicate, an unknown number and a sixth valid entry. | [Grouped results and rejections](uc3-android-light-grouped-and-rejections.png) and [five-item limit](uc3-android-dark-five-item-limit.png). |
| D8 Windows fallback | Try manual tracking, pick a local photo, request location, pick a CSV and save a report. Record what your laptop supports, the exact feedback when something is unavailable, and both rendered label formats. | [Windows Label verification](../../evidence/branch-label-windows.md). Record the results of the other Windows checks separately. |

For D1, keep one line per attempt with format, surface, elapsed ms, result and
screenshot. For D3, keep one line per attempt with environment, accuracy mode,
attempt number, elapsed ms, reported metres and result. Add the date and test
conditions once at the top of each set.
