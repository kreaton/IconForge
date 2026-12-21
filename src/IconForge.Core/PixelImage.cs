namespace IconForge.Core;

/// <summary>An image as 32-bit BGRA with straight (not premultiplied) alpha, top row first.</summary>
public sealed class PixelImage
{
    public PixelImage(int width, int height, byte[] bgra)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentNullException.ThrowIfNull(bgra);
        if (bgra.Length != (long)width * height * 4)
            throw new ArgumentException("Pixel buffer does not match the dimensions.", nameof(bgra));

        Width = width;
        Height = height;
        Bgra = bgra;
    }

    public int Width { get; }
    public int Height { get; }
    public byte[] Bgra { get; }

    public bool IsOpaque
    {
        get
        {
            for (var i = 3; i < Bgra.Length; i += 4)
                if (Bgra[i] != 255) return false;
            return true;
        }
    }

    public PixelImage Crop(int x, int y, int width, int height)
    {
        if (x < 0 || y < 0 || x + width > Width || y + height > Height)
            throw new ArgumentOutOfRangeException(nameof(x), "Crop is outside the image.");

        var result = new byte[width * height * 4];
        for (var row = 0; row < height; row++)
            Buffer.BlockCopy(Bgra, ((y + row) * Width + x) * 4, result, row * width * 4, width * 4);
        return new PixelImage(width, height, result);
    }

    /// <summary>Removes fully transparent borders. An entirely transparent image is returned unchanged.</summary>
    public PixelImage TrimTransparent()
    {
        int left = Width, top = Height, right = -1, bottom = -1;
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (Bgra[(y * Width + x) * 4 + 3] == 0) continue;
            left = Math.Min(left, x);
            right = Math.Max(right, x);
            top = Math.Min(top, y);
            bottom = Math.Max(bottom, y);
        }

        if (right < 0 || (left == 0 && top == 0 && right == Width - 1 && bottom == Height - 1))
            return this;
        return Crop(left, top, right - left + 1, bottom - top + 1);
    }

    public PixelImage CropToCenterSquare()
    {
        if (Width == Height) return this;
        var side = Math.Min(Width, Height);
        return Crop((Width - side) / 2, (Height - side) / 2, side, side);
    }
}
