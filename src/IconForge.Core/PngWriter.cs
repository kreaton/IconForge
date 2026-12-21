using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace IconForge.Core;

/// <summary>Writes 8-bit PNG files.</summary>
public static class PngWriter
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    /// <summary>RGB when the image is fully opaque, RGBA otherwise.</summary>
    public static byte[] Encode(PixelImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return Encode(image, image.IsOpaque ? 3 : 4);
    }

    /// <summary>Always RGBA. PNG images inside an .ico file must be 32-bit.</summary>
    public static byte[] Encode32(PixelImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return Encode(image, 4);
    }

    private static byte[] Encode(PixelImage image, int channels)
    {

        using var output = new MemoryStream();
        output.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, image.Width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], image.Height);
        header[8] = 8;                                  // bit depth
        header[9] = (byte)(channels == 3 ? 2 : 6);      // color type
        header[10] = header[11] = header[12] = 0;       // deflate, adaptive filtering, no interlace
        WriteChunk(output, "IHDR", header);

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
            WriteScanlines(zlib, image, channels);
        WriteChunk(output, "IDAT", compressed.ToArray());
        WriteChunk(output, "IEND", []);

        return output.ToArray();
    }

    private static void WriteScanlines(Stream stream, PixelImage image, int channels)
    {
        var stride = image.Width * channels;
        var current = new byte[stride];
        var previous = new byte[stride];
        var candidate = new byte[stride];
        var best = new byte[stride];

        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                var s = (y * image.Width + x) * 4;
                var d = x * channels;
                current[d] = image.Bgra[s + 2];
                current[d + 1] = image.Bgra[s + 1];
                current[d + 2] = image.Bgra[s];
                if (channels == 4) current[d + 3] = image.Bgra[s + 3];
            }

            var bestScore = long.MaxValue;
            byte bestFilter = 0;
            for (byte filter = 0; filter <= 4; filter++)
            {
                long score = 0;
                for (var i = 0; i < stride; i++)
                {
                    int left = i >= channels ? current[i - channels] : 0;
                    int up = previous[i];
                    int upLeft = i >= channels ? previous[i - channels] : 0;
                    var predicted = filter switch
                    {
                        1 => left,
                        2 => up,
                        3 => (left + up) / 2,
                        4 => Paeth(left, up, upLeft),
                        _ => 0,
                    };
                    candidate[i] = (byte)(current[i] - predicted);
                    score += Math.Abs((int)(sbyte)candidate[i]);
                }

                if (score >= bestScore) continue;
                bestScore = score;
                bestFilter = filter;
                (best, candidate) = (candidate, best);
            }

            stream.WriteByte(bestFilter);
            stream.Write(best);
            (previous, current) = (current, previous);
        }
    }

    private static int Paeth(int left, int up, int upLeft)
    {
        var p = left + up - upLeft;
        int pa = Math.Abs(p - left), pb = Math.Abs(p - up), pc = Math.Abs(p - upLeft);
        if (pa <= pb && pa <= pc) return left;
        return pb <= pc ? up : upLeft;
    }

    private static void WriteChunk(Stream stream, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        stream.Write(number);

        var typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        var crc = UpdateCrc(UpdateCrc(0xFFFFFFFFu, typeBytes), data) ^ 0xFFFFFFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(number, crc);
        stream.Write(number);
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
            crc = CrcTable[(crc ^ value) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }
}
