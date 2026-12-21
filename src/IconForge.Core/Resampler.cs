namespace IconForge.Core;

/// <summary>
/// Lanczos-3 resampling in premultiplied alpha, so transparent pixels never bleed their color
/// into the edges. Large reductions are first halved repeatedly to keep the work small.
/// </summary>
public static class Resampler
{
    public static PixelImage Resize(PixelImage source, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        if (source.Width == width && source.Height == height) return source;

        int w = source.Width, h = source.Height;

        // For big reductions, premultiply and halve in one step: a quarter of the memory.
        var pixels = w >= width * 4 && h >= height * 4
            ? PremultiplyHalved(source, ref w, ref h)
            : Premultiply(source);

        while (w >= width * 4 && h >= height * 4)
            pixels = Halve(pixels, ref w, ref h);

        pixels = ResampleHorizontal(pixels, w, h, width);
        pixels = ResampleVertical(pixels, width, h, height);
        return Unpremultiply(pixels, width, height);
    }

    private static float[] Premultiply(PixelImage image)
    {
        var src = image.Bgra;
        var dst = new float[src.Length];
        for (var i = 0; i < src.Length; i += 4)
        {
            var alpha = src[i + 3] / 255f;
            dst[i] = src[i] * alpha;
            dst[i + 1] = src[i + 1] * alpha;
            dst[i + 2] = src[i + 2] * alpha;
            dst[i + 3] = src[i + 3];
        }
        return dst;
    }

    private static float[] PremultiplyHalved(PixelImage image, ref int width, ref int height)
    {
        int newWidth = (width + 1) / 2, newHeight = (height + 1) / 2;
        var src = image.Bgra;
        var dst = new float[newWidth * newHeight * 4];
        for (var y = 0; y < newHeight; y++)
        for (var x = 0; x < newWidth; x++)
        {
            var o = (y * newWidth + x) * 4;
            for (var n = 0; n < 4; n++)
            {
                var sx = Math.Min(2 * x + n % 2, width - 1);
                var sy = Math.Min(2 * y + n / 2, height - 1);
                var i = (sy * width + sx) * 4;
                var alpha = src[i + 3] / 255f;
                dst[o] += 0.25f * src[i] * alpha;
                dst[o + 1] += 0.25f * src[i + 1] * alpha;
                dst[o + 2] += 0.25f * src[i + 2] * alpha;
                dst[o + 3] += 0.25f * src[i + 3];
            }
        }
        width = newWidth;
        height = newHeight;
        return dst;
    }

    private static PixelImage Unpremultiply(float[] src, int width, int height)
    {
        var dst = new byte[width * height * 4];
        for (var i = 0; i < dst.Length; i += 4)
        {
            var alpha = Math.Clamp(src[i + 3], 0f, 255f);
            var rounded = (byte)MathF.Round(alpha);
            if (rounded == 0) continue;

            var scale = 255f / alpha;
            for (var c = 0; c < 3; c++)
                dst[i + c] = (byte)MathF.Round(Math.Clamp(src[i + c] * scale, 0f, 255f));
            dst[i + 3] = rounded;
        }
        return new PixelImage(width, height, dst);
    }

    private static float[] Halve(float[] src, ref int width, ref int height)
    {
        int newWidth = (width + 1) / 2, newHeight = (height + 1) / 2;
        var dst = new float[newWidth * newHeight * 4];
        for (var y = 0; y < newHeight; y++)
        {
            var row0 = 2 * y * width;
            var row1 = Math.Min(2 * y + 1, height - 1) * width;
            for (var x = 0; x < newWidth; x++)
            {
                var x0 = 2 * x;
                var x1 = Math.Min(2 * x + 1, width - 1);
                for (var c = 0; c < 4; c++)
                {
                    dst[(y * newWidth + x) * 4 + c] = 0.25f *
                        (src[(row0 + x0) * 4 + c] + src[(row0 + x1) * 4 + c] +
                         src[(row1 + x0) * 4 + c] + src[(row1 + x1) * 4 + c]);
                }
            }
        }
        width = newWidth;
        height = newHeight;
        return dst;
    }

    private readonly record struct Kernel(int Start, float[] Weights);

    private static Kernel[] BuildKernels(int sourceLength, int targetLength)
    {
        var scale = (double)sourceLength / targetLength;
        var filterScale = Math.Max(scale, 1.0); // widen the filter when shrinking (anti-aliasing)
        var support = 3.0 * filterScale;
        var kernels = new Kernel[targetLength];

        for (var i = 0; i < targetLength; i++)
        {
            var center = (i + 0.5) * scale;
            var start = Math.Max(0, (int)Math.Floor(center - support));
            var end = Math.Min(sourceLength, (int)Math.Ceiling(center + support));
            var weights = new float[end - start];
            double sum = 0;

            for (var j = start; j < end; j++)
            {
                var weight = Lanczos3((j + 0.5 - center) / filterScale);
                weights[j - start] = (float)weight;
                sum += weight;
            }
            for (var j = 0; j < weights.Length; j++)
                weights[j] = (float)(weights[j] / sum);

            kernels[i] = new Kernel(start, weights);
        }
        return kernels;
    }

    private static double Lanczos3(double x)
    {
        x = Math.Abs(x);
        if (x < 1e-9) return 1;
        if (x >= 3) return 0;
        var px = Math.PI * x;
        return 3 * Math.Sin(px) * Math.Sin(px / 3) / (px * px);
    }

    private static float[] ResampleHorizontal(float[] src, int width, int height, int targetWidth)
    {
        if (width == targetWidth) return src;
        var kernels = BuildKernels(width, targetWidth);
        var dst = new float[targetWidth * height * 4];
        Parallel.For(0, height, y =>
        {
            for (var x = 0; x < targetWidth; x++)
            {
                var (start, weights) = kernels[x];
                float b = 0, g = 0, r = 0, a = 0;
                for (var k = 0; k < weights.Length; k++)
                {
                    var i = (y * width + start + k) * 4;
                    var weight = weights[k];
                    b += src[i] * weight;
                    g += src[i + 1] * weight;
                    r += src[i + 2] * weight;
                    a += src[i + 3] * weight;
                }
                var o = (y * targetWidth + x) * 4;
                dst[o] = b;
                dst[o + 1] = g;
                dst[o + 2] = r;
                dst[o + 3] = a;
            }
        });
        return dst;
    }

    private static float[] ResampleVertical(float[] src, int width, int height, int targetHeight)
    {
        if (height == targetHeight) return src;
        var kernels = BuildKernels(height, targetHeight);
        var dst = new float[width * targetHeight * 4];
        Parallel.For(0, targetHeight, y =>
        {
            var (start, weights) = kernels[y];
            var row = y * width * 4;
            for (var k = 0; k < weights.Length; k++)
            {
                var sourceRow = (start + k) * width * 4;
                var weight = weights[k];
                for (var i = 0; i < width * 4; i++)
                    dst[row + i] += src[sourceRow + i] * weight;
            }
        });
        return dst;
    }
}
