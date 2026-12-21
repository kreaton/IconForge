using System.Globalization;

namespace IconForge.Core;

public enum FitMode
{
    /// <summary>Keep the whole picture and pad the short side.</summary>
    Contain,
    /// <summary>Fill the square and crop the long side.</summary>
    Cover,
}

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb White => new(255, 255, 255);

    public static bool TryParse(string? text, out Rgb color)
    {
        color = default;
        var hex = text?.Trim().TrimStart('#') ?? "";
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => new string(c, 2)));
        if (hex.Length != 6 || !hex.All(char.IsAsciiHexDigit)) return false;

        var value = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        color = new Rgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }

    public override string ToString() => $"#{R:x2}{G:x2}{B:x2}";
}

public sealed record IconSetOptions
{
    public static IReadOnlyList<int> AllWindowsSizes { get; } = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];

    public FitMode Fit { get; init; } = FitMode.Contain;
    public bool TrimTransparent { get; init; } = true;

    /// <summary>Empty margin on each side, as a percentage of the icon size.</summary>
    public int PaddingPercent { get; init; }

    /// <summary>Fill behind the artwork. Null keeps transparency.</summary>
    public Rgb? Background { get; init; }

    /// <summary>Used where transparency is not allowed (Apple touch and maskable icons).</summary>
    public Rgb TileColor { get; init; } = Rgb.White;

    public IReadOnlyList<int> WindowsSizes { get; init; } = AllWindowsSizes;
    public bool IncludeWindows { get; init; } = true;
    public bool IncludeWeb { get; init; } = true;
    public bool IncludeSingleSizeIcons { get; init; }

    public string AppName { get; init; } = "My App";

    /// <summary>URL folder the web files will be served from.</summary>
    public string WebPath { get; init; } = "/";
}
