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
