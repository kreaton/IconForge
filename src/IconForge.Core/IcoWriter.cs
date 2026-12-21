using System.Buffers.Binary;

namespace IconForge.Core;

/// <summary>
/// Writes .ico files. Sizes below 256 are stored as 32-bit bitmaps, which every Windows API and
/// resource compiler understands; 256x256 is stored as PNG, as Windows expects.
/// </summary>
public static class IcoWriter
{
    private const int DirectoryHeaderSize = 6;
    private const int DirectoryEntrySize = 16;

    public static byte[] Encode(IEnumerable<PixelImage> images)
    {
        ArgumentNullException.ThrowIfNull(images);
        var ordered = images.OrderBy(i => i.Width).ToList();
        if (ordered.Count is 0 or > ushort.MaxValue)
            throw new ArgumentException("An icon needs at least one image.", nameof(images));
        if (ordered.Any(i => i.Width != i.Height || i.Width > 256))
            throw new ArgumentException("Icon images must be square and at most 256 pixels.", nameof(images));

        var payloads = ordered.Select(i => i.Width == 256 ? PngWriter.Encode32(i) : EncodeBitmap(i)).ToList();
        var offset = DirectoryHeaderSize + DirectoryEntrySize * ordered.Count;
        var file = new byte[offset + payloads.Sum(p => p.Length)];
        var span = file.AsSpan();

        BinaryPrimitives.WriteUInt16LittleEndian(span[2..], 1); // type: icon
        BinaryPrimitives.WriteUInt16LittleEndian(span[4..], (ushort)ordered.Count);

        for (var n = 0; n < ordered.Count; n++)
        {
            var entry = span.Slice(DirectoryHeaderSize + n * DirectoryEntrySize, DirectoryEntrySize);
            entry[0] = entry[1] = (byte)(ordered[n].Width % 256);          // 0 means 256
            BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], 1);       // color planes
            BinaryPrimitives.WriteUInt16LittleEndian(entry[6..], 32);      // bits per pixel
            BinaryPrimitives.WriteInt32LittleEndian(entry[8..], payloads[n].Length);
            BinaryPrimitives.WriteInt32LittleEndian(entry[12..], offset);
            payloads[n].CopyTo(span[offset..]);
            offset += payloads[n].Length;
        }
        return file;
    }

    private static byte[] EncodeBitmap(PixelImage image)
    {
        const int headerSize = 40;
        var size = image.Width;
        var pixelBytes = size * size * 4;
        var maskStride = (size + 31) / 32 * 4;
        var data = new byte[headerSize + pixelBytes + maskStride * size];
        var span = data.AsSpan();

        BinaryPrimitives.WriteInt32LittleEndian(span, headerSize);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], size);
        BinaryPrimitives.WriteInt32LittleEndian(span[8..], size * 2); // color + mask
        BinaryPrimitives.WriteUInt16LittleEndian(span[12..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(span[14..], 32);
        BinaryPrimitives.WriteInt32LittleEndian(span[20..], pixelBytes + maskStride * size);

        for (var y = 0; y < size; y++)
        {
            var bottomUp = size - 1 - y;
            Buffer.BlockCopy(image.Bgra, y * size * 4, data, headerSize + bottomUp * size * 4, size * 4);

            var maskRow = headerSize + pixelBytes + bottomUp * maskStride;
            for (var x = 0; x < size; x++)
                if (image.Bgra[(y * size + x) * 4 + 3] == 0)
                    data[maskRow + x / 8] |= (byte)(0x80 >> (x % 8));
        }
        return data;
    }
}
