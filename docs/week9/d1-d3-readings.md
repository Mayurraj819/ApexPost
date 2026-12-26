# Realme D1 and D3 readings

Device tested on Week 9 was a Realme 9 Pro (RMX3471) on Android 14.

## D1 camera scan attempts

The app displays elapsed time since detection began or restarted. It includes
the time spent bringing the label into view. Move the target away immediately
after each read so another frame cannot replace the displayed time. Open
matching [QR](../../evidence/branch-label-QR_CODE.png) or
[Code128](../../evidence/branch-label-CODE_128.png) on the laptop, or use a
printed copy for the paper test.

| Attempt | Format | Surface | Elapsed ms | Result | Screenshot |
| --- | --- | --- | ---: | --- | --- |
| 1 | QR | Laptop display | 3020 | First read accepted `APX-12345678`. The scanner read the same QR again and rejected it as a duplicate at 2077 ms. | [Repeat-read screenshot](d1-01-realme-laptop-qr.png) |
| 2 | Code128 | Laptop display | 4755 | The Realme decoded `APX-12345678` and rejected it as already in the bag. | [Code128 result](d1-02-realme-laptop-code128.png) |
| 3 | QR | Laptop display | 3835 | The Realme decoded `APX-12345678` and added it to the new bag. | [QR result](d1-03-realme-laptop-qr.png) |
| 4 | Parcel barcode, format not displayed | Printed parcel label | 26689 | The Realme decoded the barcode. The app identified the value as a non-ApexPost tracking number, so it did not add a shipment. | `d1-04-printed-parcel.png` in the laptop's local `%TEMP%/ApexPost-D1-private` folder. The image contains parcel data. |

## D3 location attempts

Run three attempts per mode indoors and repeat outdoors. Keep the phone in
the same position for each set so the mode comparison has similar conditions.
Record the reported accuracy in metres. Record a timeout as observed. Keep
precise coordinates out of the shared readings and screenshots.

| Environment | Mode | Attempt | Elapsed ms | Reported accuracy (m) | Result | Screenshot |
| --- | --- | ---: | ---: | ---: | --- | --- |
| Indoor | Medium | 1 | 384 | 100 | Fix | d3-indoor-Medium-1.png |
| Indoor | Medium | 2 | 73 | 41 | Fix | d3-indoor-Medium-2.png |
| Indoor | Medium | 3 | 64 | 49 | Fix | d3-indoor-Medium-3.png |
| Indoor | High | 1 | 63 | 60 | Fix | d3-indoor-High-1.png |
| Indoor | High | 2 | 69 | 69 | Fix | d3-indoor-High-2.png |
| Indoor | High | 3 | 56 | 78 | Fix | d3-indoor-High-3.png |
| Outdoor | Medium | 1 | 345 | 100 | Fix | d3-outdoor-Medium-1.png |
| Outdoor | Medium | 2 | 52 | 69 | Fix | d3-outdoor-Medium-2.png |
| Outdoor | Medium | 3 | 45 | 114 | Fix | d3-outdoor-Medium-3.png |
| Outdoor | High | 1 | 2162 | 5 | Fix | d3-outdoor-High-1.png |
| Outdoor | High | 2 | 3364 | 5 | Fix | d3-outdoor-High-2.png |
| Outdoor | High | 3 | 2218 | 8 | Fix | d3-outdoor-High-3.png |

Indoor medians were 73 ms and 49 m for Medium, and 63 ms and 69 m for High.
Outdoor medians were 52 ms and 100 m for Medium, and 2218 ms and 5 m for High.
These are the Realme's reported readings. Requests were consecutive in the
same session and may have used recent location fixes. The twelve raw screenshots
are in the laptop's local `%TEMP%/ApexPost-D3-private` folder because they show
precise coordinates.
