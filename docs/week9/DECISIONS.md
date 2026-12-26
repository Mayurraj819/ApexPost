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

**My choice and why:** [Add which format you would use first and why.]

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

**My choice and why:** [Add which mode you would use for a quick branch lookup
and which you would use to record a parcel intake.]
