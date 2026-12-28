# Week 9 Windows verification

Tested the Windows Debug build on the laptop against the local HTTPS
development API. The Windows label and barcode decode are documented in
the [label report](../../evidence/branch-label-windows.md).

| Flow | Actual result |
| --- | --- |
| Manual lookup | Nine tracking digits stayed visible and Submit stayed disabled. Removing the extra digit enabled Submit. Enter opened Details for the newly imported fixture. The entry text still appeared red immediately after correction. [Invalid input](uc1-windows-invalid-tracking.jpg) · [Created shipment](uc1-windows-manual-lookup.jpg) |
| Counter intake photo picker | Picked the known QR test PNG from disk for `APX-12345678`. It appeared in the preview and Windows stored 967 of 967 original bytes. [Photo preview](uc2-windows-photo-pick.jpg) |
| Location | High returned a fix in 305 ms with 212 m reported accuracy. Save returned to shipment details. The exported record contained latitude, longitude and the same reported accuracy. |
| End-of-day export | The report showed one parcel and Good: 1. Save As wrote a CSV. Readback found one row for `APX-12345678`, condition Good, GPS and `photo=yes`. The [shared copy](uc7-windows-daily-export-redacted.csv) redacts latitude and longitude. It is the evidence for the report because both the report screen and original file show the precise fix. |
| CSV picker and preview | Opened [the fixture](windows-import-fixture.csv) through the Windows picker and saw two valid rows and one invalid row. [Preview](uc5-windows-import-preview.jpg) |
| CSV import | The API created `APX-90000101` and returned HTTP 409 for existing `APX-90000001`. The malformed tracking number stayed in the invalid group. [Import result](uc5-windows-import-result.jpg) · [Invalid row](uc5-windows-import-invalid-row.jpg) |

For a fresh import result, `APX-90000001` must already exist and the second
tracking number must be unused. Repeating the same fixture against this
database will return a conflict for the shipment that was just created.

The LocalDB regression rerun passed all 99 tests in `ApexPost.Tests` with
zero failures and zero skips.

## Follow-up screenshots

- The Windows image picker decoded the [QR image](uc1-windows-qr-image-decoded.jpg)
  as `APX-12345678` in 243 ms and added it to the bag. The
  [Code128 image](uc1-windows-code128-image-decoded.jpg) decoded the same
  number in 79 ms and was correctly rejected as a duplicate.
- A separate High request on the Windows branch finder returned a fix in
  9,515 ms with 149 m reported accuracy. The [GPS screenshot](uc6-windows-location-fix.png)
  is cropped just above the coordinate line.
- A separate export run shows one Good intake and the
  [successful save](uc7-windows-report-saved.jpg). This run used the Windows
  photo-only fallback, and the [saved CSV](uc7-windows-report-screenshot-fixture.csv)
  contains the matching row with GPS fields blank. The earlier redacted export
  above records the separate GPS-enabled intake.
