# Windows shipment label verification

Tested ApexPost.Branch in Windows Debug (net10.0-windows10.0.19041.0) with ZXing.Net.Maui.Controls 0.7.4 and tracking number `APX-12345678`.

## Failure before the fix

Selecting Label in shipment details reached `DetailsModel.Label()` at Browse.cs line 81. The shipment lookup returned HTTP 200. WinUI reported `Frame.NavigationFailed` with HRESULT `0x8000FFFF` at its generated unhandled-exception breakpoint. The first-chance encoding lookup for SJIS was handled.

The same LabelPage with a local shipment reproduced the failure independently of the API. A temporary CLR first-chance listener paused Visual Studio before WinUI wrapped the exception. Selected frames from the debugger, in throw-site order, were

```text
System.NotSupportedException: Unable to expand length of this stream beyond its capacity.
System.IO.UnmanagedMemoryStream.WriteCore
System.IO.UnmanagedMemoryStream.Write
WindowsRuntimeBufferExtensions.WindowsRuntimeBufferUnmanagedMemoryStream.Write
ZXing.Net.Maui.WriteableBitmapRenderer.Render
ZXing.BarcodeWriter<Microsoft.UI.Xaml.Media.Imaging.WriteableBitmap>.Write
ZXing.Net.Maui.BarcodeGeneratorViewHandler.UpdateBarcode
ZXing.Net.Maui.BarcodeGeneratorViewHandler.ConnectHandler
```

The Windows handler writes during connection, before it has the arranged size. With a zero height request the Code128 encoder produced a one-row matrix. The Windows renderer reserves 16 rows for text, exceeding the fixed pixel buffer. The page now reserves layout space and defers the Windows Code128 value until after arrangement.

## Verification

The temporary test window used the actual LabelPage with sample data and disabled its Appearing network request. It read each WinUI WriteableBitmap pixel buffer as BGRA32 and passed those pixels to BarcodeReaderGeneric. The PNGs contain the same bitmap pixels. No camera or physical printer was used.

| Native bitmap | Dimensions | Decoded format | Decoded payload |
| --- | --- | --- | --- |
| [QR](branch-label-QR_CODE.png) | 180 × 180 | QR_CODE | APX-12345678 |
| [Code 128](branch-label-CODE_128.png) | 374 × 95 | CODE_128 | APX-12345678 |

The listener, sample window and bitmap export code were removed after testing.

## Final Windows build

After rebuilding without diagnostics, I opened Shipments → APX-12345678 → Details → Label in the signed-in app. The page showed the tracking number, Pune, 2.50 kg and both complete barcodes. Back returned to Details. Selecting Label a second time displayed both barcodes again. Visual Studio remained running without an unhandled exception on either attempt.
