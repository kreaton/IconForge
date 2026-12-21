using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IconForge.Core;

public sealed record IconFile(string RelativePath, byte[] Content);

public static class IconSetExporter
{
    private static readonly int[] FaviconSizes = [16, 32, 48];

    /// <summary>Creates every file in memory, so nothing is written unless the whole set succeeds.</summary>
    public static IReadOnlyList<IconFile> Build(
        PixelImage source, IconSetOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IncludeWindows && !options.IncludeWeb)
            throw new ArgumentException("Choose Windows icons, web icons, or both.");

        var renderer = new IconRenderer(source, options);
        var files = new List<IconFile>();

        PixelImage Render(int size, IconKind kind = IconKind.Standard)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return renderer.Render(size, kind);
        }

        void Add(string path, byte[] content) => files.Add(new IconFile(path, content));

        if (options.IncludeWindows)
        {
            var sizes = options.WindowsSizes.Distinct().Order().ToList();
            if (sizes.Count == 0 || sizes[0] < 1 || sizes[^1] > 256)
                throw new ArgumentException("Choose at least one Windows size between 1 and 256.");

            var images = sizes.Select(s => Render(s)).ToList();
            Add("windows/app.ico", IcoWriter.Encode(images));
            if (options.IncludeSingleSizeIcons)
                foreach (var image in images)
                    Add($"windows/single/icon-{image.Width}.ico", IcoWriter.Encode([image]));
        }

        if (options.IncludeWeb)
        {
            Add("web/favicon.ico", IcoWriter.Encode(FaviconSizes.Select(s => Render(s))));
            foreach (var size in new[] { 16, 32, 48, 96 })
                Add($"web/favicon-{size}x{size}.png", PngWriter.Encode(Render(size)));
            Add("web/apple-touch-icon.png", PngWriter.Encode(Render(180, IconKind.AppleTouch)));
            Add("web/icon-192.png", PngWriter.Encode(Render(192)));
            Add("web/icon-512.png", PngWriter.Encode(Render(512)));
            Add("web/icon-maskable-512.png", PngWriter.Encode(Render(512, IconKind.Maskable)));
            Add("web/site.webmanifest", Utf8(Manifest(options)));
            Add("web/head-snippet.html", Utf8(HeadSnippet(options)));
        }

        return files;
    }

    /// <summary>Returns the files in <paramref name="files"/> that already exist in the folder.</summary>
    public static IReadOnlyList<string> FindExisting(IEnumerable<IconFile> files, string folder) =>
        files.Select(f => f.RelativePath).Where(p => File.Exists(Path.Combine(folder, p))).ToList();

    public static void Save(IEnumerable<IconFile> files, string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        foreach (var file in files)
        {
            var path = Path.Combine(folder, file.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, file.Content);
        }
    }

    private static byte[] Utf8(string text) => new UTF8Encoding(false).GetBytes(text);

    private static string Manifest(IconSetOptions options)
    {
        static JsonNode Icon(string src, int size, string purpose) => new JsonObject
        {
            ["src"] = src,
            ["sizes"] = $"{size}x{size}",
            ["type"] = "image/png",
            ["purpose"] = purpose,
        };

        // Icon paths are relative to the manifest, so they work from any folder.
        var manifest = new JsonObject
        {
            ["name"] = options.AppName,
            ["short_name"] = options.AppName,
            ["icons"] = new JsonArray(
                Icon("icon-192.png", 192, "any"),
                Icon("icon-512.png", 512, "any"),
                Icon("icon-maskable-512.png", 512, "maskable")),
            ["theme_color"] = options.TileColor.ToString(),
            ["background_color"] = options.TileColor.ToString(),
            ["display"] = "standalone",
        };
        return manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static string HeadSnippet(IconSetOptions options)
    {
        var path = options.WebPath.Trim();
        if (!path.EndsWith('/')) path += "/";
        path = WebUtility.HtmlEncode(path);

        return $"""
            <!-- Paste inside <head> -->
            <link rel="icon" href="{path}favicon.ico" sizes="48x48">
            <link rel="icon" type="image/png" sizes="96x96" href="{path}favicon-96x96.png">
            <link rel="icon" type="image/png" sizes="32x32" href="{path}favicon-32x32.png">
            <link rel="icon" type="image/png" sizes="16x16" href="{path}favicon-16x16.png">
            <link rel="apple-touch-icon" sizes="180x180" href="{path}apple-touch-icon.png">
            <link rel="manifest" href="{path}site.webmanifest">
            <meta name="theme-color" content="{options.TileColor}">

            """;
    }
}
