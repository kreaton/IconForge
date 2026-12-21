namespace IconForge.Core;

public enum IconKind
{
    /// <summary>Favicons, Windows icons and ordinary web app icons.</summary>
    Standard,
    /// <summary>iOS home screen icon: opaque, with a little breathing room.</summary>
    AppleTouch,
    /// <summary>Android adaptive icon: opaque, artwork kept inside the circular safe zone.</summary>
    Maskable,
}

/// <summary>Renders one source image at any size. The preview and the export both use this.</summary>
public sealed class IconRenderer
{
    // Nothing larger than 512 px is produced, so bigger artwork is reduced once up front.
    private const int WorkingSide = 2048;

    private readonly PixelImage _artwork;
    private readonly IconSetOptions _options;
    private readonly Lazy<double> _reach;

    public IconRenderer(PixelImage source, IconSetOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        _options = options;

        var artwork = options.TrimTransparent ? source.TrimTransparent() : source;
        artwork = options.Fit == FitMode.Cover ? artwork.CropToCenterSquare() : artwork;

        var longest = Math.Max(artwork.Width, artwork.Height);
        if (longest > WorkingSide)
        {
            artwork = Resampler.Resize(artwork,
                Math.Max(1, (int)Math.Round((double)artwork.Width * WorkingSide / longest)),
                Math.Max(1, (int)Math.Round((double)artwork.Height * WorkingSide / longest)));
        }

        _artwork = artwork;
        _reach = new Lazy<double>(() => Reach(_artwork));
    }

    /// <summary>
    /// Distance from the center to the farthest visible pixel, as a fraction of the longer side.
    /// A full square is 0.707, a circle 0.5.
    /// </summary>
    private static double Reach(PixelImage image)
    {
        double farthest = 0;
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
        {
            // Ignore the near-invisible ringing that resampling can leave behind.
            if (image.Bgra[(y * image.Width + x) * 4 + 3] < 8) continue;
            var dx = Math.Abs(x + 0.5 - image.Width / 2.0) + 0.5;
            var dy = Math.Abs(y + 0.5 - image.Height / 2.0) + 0.5;
            farthest = Math.Max(farthest, dx * dx + dy * dy);
        }
        return Math.Sqrt(farthest) / Math.Max(image.Width, image.Height);
    }

    public PixelImage Render(int size, IconKind kind = IconKind.Standard)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);

        var (minimumPadding, background) = kind switch
        {
            IconKind.AppleTouch => (8, _options.Background ?? _options.TileColor),
            IconKind.Maskable => (10, _options.Background ?? _options.TileColor),
            _ => (0, _options.Background),
        };

        var padding = Math.Clamp(Math.Max(_options.PaddingPercent, minimumPadding), 0, 40);
        var inner = Math.Max(1, size - 2 * (int)Math.Round(size * padding / 100.0));
        // Android may crop to a circle with a radius of 40% of the icon.
        if (kind == IconKind.Maskable && _reach.Value > 0)
            inner = Math.Max(1, Math.Min(inner, (int)(0.4 * size / _reach.Value)));
        var scale = (double)inner / Math.Max(_artwork.Width, _artwork.Height);
        var width = Math.Clamp((int)Math.Round(_artwork.Width * scale), 1, inner);
        var height = Math.Clamp((int)Math.Round(_artwork.Height * scale), 1, inner);

        var resized = Resampler.Resize(_artwork, width, height);
        var canvas = new byte[size * size * 4];
        int left = (size - width) / 2, top = (size - height) / 2;
        for (var y = 0; y < height; y++)
            Buffer.BlockCopy(resized.Bgra, y * width * 4, canvas, ((top + y) * size + left) * 4, width * 4);

        if (background is { } color) Flatten(canvas, color);
        return new PixelImage(size, size, canvas);
    }

    private static void Flatten(byte[] bgra, Rgb color)
    {
        for (var i = 0; i < bgra.Length; i += 4)
        {
            var alpha = bgra[i + 3];
            bgra[i] = Blend(bgra[i], color.B, alpha);
            bgra[i + 1] = Blend(bgra[i + 1], color.G, alpha);
            bgra[i + 2] = Blend(bgra[i + 2], color.R, alpha);
            bgra[i + 3] = 255;
        }
    }

    private static byte Blend(byte over, byte under, byte alpha) =>
        (byte)((over * alpha + under * (255 - alpha) + 127) / 255);
}
