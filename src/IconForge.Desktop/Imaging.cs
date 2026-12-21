using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using IconForge.Core;

namespace IconForge.Desktop;

/// <summary>Converts between WPF bitmaps and the library's pixel buffers.</summary>
internal static class Imaging
{
    private const int MaximumSide = 8192;

    public static PixelImage LoadPng(string path)
    {
        using var stream = File.OpenRead(path);

        // PngBitmapDecoder rejects anything that is not really a PNG, whatever the extension says.
        var decoder = new PngBitmapDecoder(
            stream,
            BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile,
            BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];

        if (frame.PixelWidth > MaximumSide || frame.PixelHeight > MaximumSide)
            throw new InvalidDataException($"The image is larger than {MaximumSide} x {MaximumSide} pixels.");

        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return new PixelImage(converted.PixelWidth, converted.PixelHeight, pixels);
    }

    public static BitmapSource ToBitmap(PixelImage image)
    {
        var bitmap = BitmapSource.Create(
            image.Width, image.Height, 96, 96, PixelFormats.Bgra32, null, image.Bgra, image.Width * 4);
        bitmap.Freeze();
        return bitmap;
    }
}
