# Week 9 decisions

## D1 — Barcode scanning

I used my Realme 9 Pro to scan the QR and Code128 for shipment
`APX-12345678` from my laptop screen.

| Scan | Elapsed time | What happened |
| --- | ---: | --- |
| QR on laptop | 3,020 ms | The scanner read the tracking number and added it to the bag. |
| Code128 on laptop | 4,755 ms | The scanner read the same tracking number and flagged it as already in the bag. |
| QR on laptop, second attempt | 3,835 ms | The scanner read the tracking number and added it to a new bag. |
| Barcode on a printed parcel | 26,689 ms | The scanner read the barcode. The app identified it as a non-ApexPost tracking number and left the bag unchanged. |

Both laptop formats worked. Both QR attempts were quicker than the laptop Code128 attempt. The timer includes
the time I took to bring the label into view, so I would repeat both scans
before deciding which format is consistently faster. The parcel test used a
different barcode, so I would use the same barcode on paper and screen to
compare the two surfaces directly.
See the [readings and screenshots](d1-d3-readings.md).

**My choice.** My decision on D1 is to Use QR first when scanning a label on a screen and keep Code128
on the label for linear scanners. Both formats worked on my phone, so printing
both gives the operator a choice. Keep manual entry as a fallback when the
camera is unavailable or the label is damaged.

## D2 — Parcel photo size

| Capture | Original | Stored |
| --- | ---: | ---: |
| Reduce size on | 3,431,574 bytes | 119,166 bytes |
| Reduce size off | 3,470,172 bytes | 3,470,172 bytes |

The reduced capture used 96.53% less storage than its own original. The
handwritten label was visible in both previews. These were separate captures,
so I did not compare them pixel for pixel. Retake replaced the draft photo and
Remove cleared it. The existing saved intake still had its photo and GPS.
[Reduced capture](uc2-android-retake-before.png) ·
[Unreduced retake](uc2-android-retake-after.png) ·
[After removal](uc2-android-draft-photo-removed.png)

**My choice.** My decision on D2 is to Keep Reduce size on for routine intake. Turn it off when small
text or damage detail needs a closer look. The trade-off is storage against
fine detail. Next, I would compare legibility using the same source image
before and after compression.

## D3 — GPS accuracy

I tested Medium and High on my Realme 9 Pro. I ran each mode three times
indoors and three times outdoors. All twelve requests returned a fix.

| Location | Mode | Median time | Median reported accuracy |
| --- | --- | ---: | ---: |
| Indoors | Medium | 73 ms | 49 m |
| Indoors | High | 63 ms | 69 m |
| Outdoors | Medium | 52 ms | 100 m |
| Outdoors | High | 2,218 ms | 5 m |

Indoors, Medium reported better median accuracy in my run. Outdoors, High
took about two seconds and reported much better accuracy. The readings came
from the phone, and consecutive requests may have used a recent location
fix. I would also test again after leaving a longer gap between requests.
See the [individual readings](d1-d3-readings.md).

**My choice.** My decision on D3 is to Start with Medium for a quick branch lookup and use High when
recording an intake location. In the outdoor test, waiting about two seconds
for High was reasonable for a 5 m reported estimate. Indoors, High did not
improve the median accuracy in this run, so I would check the reported
accuracy before saving.

## D4 — Camera and location permissions

After camera access was denied, the app offered manual tracking and showed an
Open settings action. In a separate test with device location disabled, the
intake showed no coordinates and kept Save disabled. After location was
enabled, the phone obtained a fix and the intake saved with its parcel photo.
In a separate Realme run, repeated requests with Camera and Location denied
showed the app's permanent-denial or restriction message. Open settings
opened the Android app settings. After access was restored, camera preview
started and location returned a fix in 83 ms with 100 m reported accuracy.
[Camera fallback](uc1-android-light-camera-denied.png) ·
[Location disabled](uc2-android-dark-location-disabled.png) ·
[Camera denial retry](permissions-android-camera-denial-retry.png) ·
[Location denial retry](permissions-android-location-denial-retry.png) ·
[Camera recovery](permissions-android-camera-recovered.png) ·
[Location recovery](permissions-android-location-recovered.png)

**My choice.** My decision on D4 is to Request camera access when the scanner opens and request
location when the operator asks for a fix. Keep manual tracking available and
explain how to recover through settings. This adds a step after denial, but
lets an operator continue with shipment lookup. I would show the current
permission state beside each device action so operators can see it before
retrying.

## D5 — CSV import

The preview found seven valid and five invalid rows. The live run created six
shipments and returned HTTP 409 for the existing `APX-90000001`. In a
separate cancellation run, the first row became Verify, six remained Ready,
and the app reported zero creates and zero failures. The invalid preview rows
were filtered locally, so those rows did not demonstrate an HTTP 400.
[Preview](uc5-android-preview.png) · [HTTP 409](uc5-android-import-http409.png) ·
[Cancellation](uc5-android-import-cancelled.png)

**My choice.** My decision on D5 is to Keep preview before import and submit the valid rows one by
one. It takes longer than a parallel import, but each result is easy to
follow and cancellation has a clear stopping point. Check an in-flight
Verify row against the server before retrying. I would add a check for those
rows directly from the import screen.

## D6 — Navigation and state

A valid unknown number opened the create form with the tracking number already
filled in. The closed bag summary retained the scanned items, counts and
start and close times. The saved intake appeared under shipment details
again after a cold launch.
[Prefilled create](uc1-android-dark-unknown-prefilled.png) ·
[Closed bag](uc3-android-light-closed-summary.png) ·
[Intake verification](README.md)

**My choice.** My dicision on D6 is to Pass a tracking number for shipment routes so the details can
reload with current data. Pass the in-memory bag to the scanner and summary
because those pages share the current session. Keep saved intake in local
storage. A bag session ends with the app process, so I would add draft
recovery if staff need to resume a bag after a restart.

## D7 — Dispatch bag limit

The default limit was 20. In the first run, three shipments were grouped by
city, one repeat was rejected and one unknown number was rejected. With the
limit set to five, the app kept five shipments and blocked the next valid
number. I restored the limit to 20 after testing.
[Groups and rejections](uc3-android-light-grouped-and-rejections.png) ·
[Five-item limit](uc3-android-dark-five-item-limit.png)

**My choice.** my dicision on D7 is to Keep 20 as the default and let the operator pick a smaller
limit for a small bag. Reject duplicates and unknown shipments before adding
them, and keep the counts visible. A small limit makes the bag easier to
review but requires closing bags more often. I would show a warning as the
bag approaches its limit.

## D8 — Windows fallback

The Windows scanner showed manual tracking when camera scanning was unavailable.
On the laptop, both label bitmaps decoded to `APX-12345678`. The normal
Label page opened twice without the original Windows exception. The Windows
photo picker stored the full 967-byte test image. A High location request
returned a fix in 305 ms with 212 m reported accuracy. CSV import created one
shipment, reported one 409 and excluded an invalid row. The daily export
contained one intake row with GPS and photo present.
[Windows label verification](../../evidence/branch-label-windows.md) ·
[Windows photo, GPS and CSV results](windows-verification.md)

**My choice.** My dicision to Use Windows for manual tracking and for displaying both label
formats. Offer photo picking when a camera is unavailable and show clear
feedback when Windows cannot get a location fix. The desktop fallback keeps
counter work moving but takes extra steps. I would repeat the location check
on a laptop with location disabled to verify the wording of that fallback.
