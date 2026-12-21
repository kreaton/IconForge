using System.Windows.Media.Imaging;
using IconForge.Core;

namespace IconForge.Desktop;

/// <summary>One tile in the preview. <paramref name="DisplaySize"/> is in WPF units.</summary>
public sealed record PreviewItem(BitmapSource Image, double DisplaySize, string Label);

/// <summary>Everything the preview needs, rendered off the UI thread.</summary>
internal sealed record PreviewSet(
    IReadOnlyDictionary<int, BitmapSource> Standard,
    BitmapSource AppleTouch,
    BitmapSource Maskable)
{
    private static readonly int[] ContextSizes = [16, 24, 32, 48, 96, 180, 192, 512];

    public static PreviewSet Render(PixelImage source, IconSetOptions options, CancellationToken token)
    {
        var renderer = new IconRenderer(source, options);
        var standard = new SortedDictionary<int, BitmapSource>();

        foreach (var size in options.WindowsSizes.Concat(ContextSizes).Distinct())
        {
            token.ThrowIfCancellationRequested();
            standard[size] = Imaging.ToBitmap(renderer.Render(size));
        }

        token.ThrowIfCancellationRequested();
        var apple = Imaging.ToBitmap(renderer.Render(180, IconKind.AppleTouch));
        var maskable = Imaging.ToBitmap(renderer.Render(512, IconKind.Maskable));
        return new PreviewSet(standard, apple, maskable);
    }
}
