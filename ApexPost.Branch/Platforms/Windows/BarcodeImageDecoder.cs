using Windows.Graphics.Imaging;
using ZXing;
using ZXing.Common;

namespace ApexPost.Branch;

/// <summary>Decode a user-selected Windows image without a live camera or new dependencies.</summary>
internal static class BarcodeImageDecoder
{
    private const long MaxFileBytes = 25 * 1024 * 1024;
    private const long MaxPixels = 24_000_000;

    internal static async Task<string?> DecodeAsync(FileResult file)
    {
        try
        {
            await using var source = await file.OpenReadAsync();
            if (!source.CanSeek)
                throw new DeviceOperationException("Choose an image saved locally on your computer.");
            if (source.Length > MaxFileBytes)
                throw new DeviceOperationException("Choose an image smaller than 25 MB.");

            using var randomAccess = source.AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(randomAccess);
            var width = checked((int)decoder.PixelWidth);
            var height = checked((int)decoder.PixelHeight);
            if (width <= 0 || height <= 0 || (long)width * height > MaxPixels)
                throw new DeviceOperationException("Choose an image no larger than 24 megapixels.");

            // Decode the actual bitmap pixels, not a filename or the barcode's display text.
            // ZXing's AutoRotate handles sideways images (including camera photos).
            var data = await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform(),
                ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.ColorManageToSRgb);
            var pixels = data.DetachPixelData();

            return await Task.Run(() =>
            {
                var reader = new BarcodeReaderGeneric
                {
                    AutoRotate = true,
                    Options = new DecodingOptions
                    {
                        TryHarder = true,
                        PossibleFormats = [BarcodeFormat.QR_CODE, BarcodeFormat.CODE_128]
                    }
                };
                var luminance = new RGBLuminanceSource(pixels, width, height, RGBLuminanceSource.BitmapFormat.BGRA32);
                return reader.Decode(luminance)?.Text;
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            System.Runtime.InteropServices.COMException or ArgumentException or NotSupportedException or OverflowException)
        {
            System.Diagnostics.Debug.WriteLine(ex.GetType().Name);
            throw new DeviceOperationException("Cannot read this barcode image. Choose a valid PNG, JPG, JPEG or BMP file.");
        }
    }
}
