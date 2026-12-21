using System.Buffers.Binary;
using System.Text.Json;
using IconForge.Core;

var failures = 0;

void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {name}");
    if (!condition) failures++;
}

static PixelImage Solid(int width, int height, byte b, byte g, byte r, byte a)
{
    var data = new byte[width * height * 4];
    for (var i = 0; i < data.Length; i += 4)
        (data[i], data[i + 1], data[i + 2], data[i + 3]) = (b, g, r, a);
    return new PixelImage(width, height, data);
}

static byte Alpha(PixelImage image, int x, int y) => image.Bgra[(y * image.Width + x) * 4 + 3];

var red = Solid(512, 512, 0, 0, 255, 255);
var files = IconSetExporter.Build(red, new IconSetOptions { AppName = "Test \"App\"", IncludeSingleSizeIcons = true });
byte[] Content(string path) => files.Single(f => f.RelativePath == path).Content;

var ico = Content("windows/app.ico");
var count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
Check("app.ico holds every Windows size", count == IconSetOptions.AllWindowsSizes.Count);

var end = 6 + 16 * count;
var contiguous = true;
for (var n = 0; n < count; n++)
{
    var entry = ico.AsSpan(6 + 16 * n, 16);
    contiguous &= BinaryPrimitives.ReadInt32LittleEndian(entry[12..]) == end;
    end += BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
}
Check("app.ico offsets and lengths are consistent", contiguous && end == ico.Length);
Check("256px entry is written as 0", ico[6 + 16 * (count - 1)] == 0);
Check("single-size icons are written", files.Count(f => f.RelativePath.StartsWith("windows/single/")) == count);

var small = new IconRenderer(red, new IconSetOptions()).Render(16);
Check("a solid color survives resizing", small.Bgra.SequenceEqual(Solid(16, 16, 0, 0, 255, 255).Bgra));

var wide = new IconRenderer(Solid(200, 100, 255, 0, 0, 255), new IconSetOptions()).Render(32);
Check("contain pads the short side", Alpha(wide, 16, 0) == 0 && Alpha(wide, 16, 16) == 255 && Alpha(wide, 0, 16) == 255);

var cover = new IconRenderer(Solid(200, 100, 255, 0, 0, 255), new IconSetOptions { Fit = FitMode.Cover }).Render(32);
Check("cover fills the square", cover.IsOpaque);

var clear = new IconRenderer(Solid(64, 64, 0, 0, 0, 0), new IconSetOptions()).Render(32, IconKind.AppleTouch);
Check("Apple touch icon is opaque tile color", clear.IsOpaque && clear.Bgra[0] == 255);

var dot = Solid(100, 100, 0, 0, 0, 0);
for (var y = 40; y < 60; y++)
    for (var x = 40; x < 60; x++)
        dot.Bgra[(y * 100 + x) * 4 + 3] = 255;
Check("trim removes transparent borders", dot.TrimTransparent() is { Width: 20, Height: 20 });

var maskable = new IconRenderer(red, new IconSetOptions { TileColor = new Rgb(0, 0, 0) }).Render(100, IconKind.Maskable);
var outsideSafeZone = 0;
for (var y = 0; y < 100; y++)
    for (var x = 0; x < 100; x++)
        if (maskable.Bgra[(y * 100 + x) * 4 + 2] != 0 && Math.Sqrt(Math.Pow(x + 0.5 - 50, 2) + Math.Pow(y + 0.5 - 50, 2)) > 40)
            outsideSafeZone++;
Check("maskable art stays inside the safe circle", outsideSafeZone == 0 && maskable.Bgra[(50 * 100 + 50) * 4 + 2] == 255);

var huge = new IconRenderer(Solid(6000, 3000, 0, 255, 0, 255), new IconSetOptions()).Render(64);
Check("very large sources resize correctly", Alpha(huge, 32, 32) == 255 && huge.Bgra[(32 * 64 + 32) * 4 + 1] == 255 && Alpha(huge, 32, 0) == 0);

using (var manifest = JsonDocument.Parse(Content("web/site.webmanifest")))
    Check("manifest is valid JSON with three icons",
        manifest.RootElement.GetProperty("icons").GetArrayLength() == 3 &&
        manifest.RootElement.GetProperty("name").GetString() == "Test \"App\"");

Check("colors parse", Rgb.TryParse("#0af", out var c) && c == new Rgb(0, 170, 255) && !Rgb.TryParse("blue", out _));

if (args is ["--write", var folder])
    IconSetExporter.Save(files, folder);

Console.WriteLine(failures == 0 ? "All tests passed." : $"{failures} test(s) failed.");
return failures == 0 ? 0 : 1;
