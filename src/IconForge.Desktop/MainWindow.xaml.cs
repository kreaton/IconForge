using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using IconForge.Core;
using Microsoft.Win32;

namespace IconForge.Desktop;

public partial class MainWindow : Window
{
    // Wait for typing or slider movement to pause before rendering again.
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly bool _ready;

    private PixelImage? _source;
    private PreviewSet? _previews;
    private CancellationTokenSource? _renderCancellation;
    private bool _previewCurrent;
    private bool _exporting;

    public MainWindow()
    {
        InitializeComponent();

        foreach (var size in IconSetOptions.AllWindowsSizes)
        {
            var box = new CheckBox { Content = size.ToString(), Tag = size, IsChecked = true, Width = 52, Margin = new Thickness(0, 0, 0, 4) };
            box.Click += OnSettingChanged;
            SizePanel.Children.Add(box);
        }

        _debounce.Tick += async (_, _) =>
        {
            _debounce.Stop();
            await RenderPreviewAsync();
        };

        TitleIcon.Source = AboutWindow.LargestIcon();
        StateChanged += OnWindowStateChanged;
        SourceInitialized += (_, _) => OnWindowStateChanged(this, EventArgs.Empty);
        PreviewKeyDown += OnPreviewKeyDown;

        // Change events fire while the XAML is still loading; ignore them until here.
        _ready = true;
    }

    // ----- Title bar and keys -----

    private void About_Click(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>A maximized window reaches past the screen by its resize border; pull the content back inside.</summary>
    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        bool maximized = WindowState == WindowState.Maximized;
        var border = SystemParameters.WindowResizeBorderThickness;
        WindowRoot.Margin = maximized
            ? new Thickness(border.Left + 4, border.Top + 4, border.Right + 4, border.Bottom + 4)
            : new Thickness(0);
        MaximizeButton.Content = maximized ? "\uE923" : "\uE922";
        string name = maximized ? "Restore" : "Maximize";
        MaximizeButton.ToolTip = name;
        System.Windows.Automation.AutomationProperties.SetName(MaximizeButton, name);
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        bool ctrl = System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control;
        switch (e.Key)
        {
            case System.Windows.Input.Key.O when ctrl && !_exporting:
                OnBrowse(this, e);
                break;
            case System.Windows.Input.Key.E when ctrl && ExportButton.IsEnabled:
                OnExport(this, e);
                break;
            case System.Windows.Input.Key.F1:
                About_Click(this, e);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    // ----- Loading -----

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "PNG images (*.png)|*.png", Title = "Choose a PNG" };
        if (dialog.ShowDialog(this) == true) Load(dialog.FileName);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = !_exporting && DroppedPng(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (!_exporting && DroppedPng(e) is { } path) Load(path);
    }

    private static string? DroppedPng(DragEventArgs e) =>
        e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
        files[0].EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? files[0]
            : null;

    private void Load(string path)
    {
        PixelImage image;
        try
        {
            image = Imaging.LoadPng(path);
        }
        catch (Exception ex) // decoder failures surface as several unrelated exception types
        {
            MessageBox.Show(this, $"Could not open the PNG.\n\n{ex.Message}", Title,
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _source = image;
        SourceImage.Source = Imaging.ToBitmap(image);
        DropHint.Visibility = Visibility.Collapsed;
        SourceInfo.Text = $"{Path.GetFileName(path)}  ({image.Width} x {image.Height})";

        var warnings = new List<string>();
        if (Math.Max(image.Width, image.Height) < 512)
            warnings.Add("Smaller than 512 px: the large icons will be upscaled and look soft.");
        if (image.Width != image.Height)
            warnings.Add("Not square: check the \"Non-square images\" setting.");
        SourceWarning.Text = string.Join("\n", warnings);

        if (AppNameText.Text is "" or "My App")
            AppNameText.Text = Path.GetFileNameWithoutExtension(path);

        QueuePreview();
    }

    // ----- Settings -----

    private void OnSettingChanged(object sender, RoutedEventArgs e) => QueuePreview();

    private IconSetOptions? ReadOptions(out string problem)
    {
        problem = "";

        Rgb? background = null;
        if (BackgroundBox.IsChecked == true)
        {
            if (!Rgb.TryParse(BackgroundText.Text, out var color))
            {
                problem = "Background color must look like #1a2b3c.";
                return null;
            }
            background = color;
        }

        if (!Rgb.TryParse(TileText.Text, out var tile))
        {
            problem = "Tile color must look like #1a2b3c.";
            return null;
        }

        return new IconSetOptions
        {
            Fit = FitBox.SelectedIndex == 1 ? FitMode.Cover : FitMode.Contain,
            TrimTransparent = TrimBox.IsChecked == true,
            PaddingPercent = (int)PaddingSlider.Value,
            Background = background,
            TileColor = tile,
            WindowsSizes = SizePanel.Children.OfType<CheckBox>()
                .Where(b => b.IsChecked == true).Select(b => (int)b.Tag).ToList(),
            IncludeWindows = WindowsBox.IsChecked == true,
            IncludeWeb = WebBox.IsChecked == true,
            IncludeSingleSizeIcons = SingleBox.IsChecked == true,
            AppName = string.IsNullOrWhiteSpace(AppNameText.Text) ? "My App" : AppNameText.Text.Trim(),
            WebPath = WebPathText.Text,
        };
    }

    private static string? Validate(IconSetOptions options)
    {
        if (!options.IncludeWindows && !options.IncludeWeb) return "Choose Windows, Web, or both.";
        if (options.IncludeWindows && options.WindowsSizes.Count == 0) return "Choose at least one Windows size.";
        return null;
    }

    // ----- Preview -----

    private void QueuePreview()
    {
        if (!_ready) return;

        var title = AppNameText.Text;
        TabLightTitle.Text = TabDarkTitle.Text = DesktopTitle.Text = title;

        if (_source is null) return;
        _previewCurrent = false;
        ExportButton.IsEnabled = false;
        _renderCancellation?.Cancel();
        _debounce.Stop();
        _debounce.Start();
    }

    private async Task RenderPreviewAsync()
    {
        if (_source is not { } source) return;

        var options = ReadOptions(out var problem);
        if (options is null)
        {
            StatusText.Text = problem;
            return;
        }

        _renderCancellation?.Cancel();
        var cancellation = _renderCancellation = new CancellationTokenSource();
        StatusText.Text = "Rendering preview...";

        try
        {
            var previews = await Task.Run(() => PreviewSet.Render(source, options, cancellation.Token));
            if (cancellation.IsCancellationRequested) return;

            _previews = previews;
            _previewCurrent = true;
            ShowPreviews();

            var invalid = Validate(options);
            StatusText.Text = invalid ?? "";
            ExportButton.IsEnabled = invalid is null && !_exporting;
        }
        catch (OperationCanceledException)
        {
            // A newer setting replaced this render.
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Preview failed: {ex.Message}";
        }
    }

    private void ShowPreviews()
    {
        if (_previews is not { } previews) return;

        // Divide by the DPI scale so one icon pixel is exactly one screen pixel.
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var magnify = MagnifyBox.IsChecked == true;
        var selected = SizePanel.Children.OfType<CheckBox>()
            .Where(b => b.IsChecked == true).Select(b => (int)b.Tag);

        PreviewItem Item(System.Windows.Media.Imaging.BitmapSource image, int size, string label) =>
            new(image, size / scale, label);

        SizesList.ItemsSource = (WindowsBox.IsChecked == true ? selected : [])
            .Where(previews.Standard.ContainsKey)
            .Select(size =>
            {
                var zoom = magnify && size <= 64 ? Math.Max(1, 192 / size) : 1;
                var label = zoom > 1 ? $"{size} px (x{zoom})" : $"{size} px";
                return Item(previews.Standard[size], size * zoom, label);
            })
            .ToList();

        var web = new List<PreviewItem>();
        if (WebBox.IsChecked == true)
        {
            foreach (var size in new[] { 16, 32, 48, 96 })
            {
                var zoom = magnify && size <= 64 ? Math.Max(1, 192 / size) : 1;
                web.Add(Item(previews.Standard[size], size * zoom, $"favicon {size}"));
            }
            web.Add(Item(previews.AppleTouch, 180, "Apple touch 180"));
            web.Add(Item(previews.Standard[192], 192, "app 192"));
            web.Add(Item(previews.Standard[512], 256, "app 512 (at 50%)"));
            web.Add(Item(previews.Maskable, 256, "maskable 512 (at 50%)"));
        }
        WebList.ItemsSource = web;

        WindowsHeading.Visibility = WindowsBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        WebHeading.Visibility = WebBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        // At 100% display scaling show the exact pixels; otherwise scale down a larger rendering.
        void Place(Image target, int size, int highDpiSize)
        {
            var exact = scale == 1.0;
            target.Source = previews.Standard[exact ? size : highDpiSize];
            RenderOptions.SetBitmapScalingMode(
                target, exact ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        }

        Place(TabLight, 16, 32);
        Place(TabDark, 16, 32);
        Place(Taskbar24, 24, 48);
        Place(Taskbar32, 32, 96);
        Place(Desktop48, 48, 180);

        AppleTile.Background = new ImageBrush(previews.AppleTouch);

        // Launchers may crop a maskable icon to its central 80%, so preview that worst case.
        ImageBrush Masked() => new(previews.Maskable)
        {
            Viewbox = new Rect(0.1, 0.1, 0.8, 0.8),
            ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
        };
        MaskableCircle.Fill = Masked();
        MaskableSquircle.Background = Masked();
    }

    private void OnMagnifyChanged(object sender, RoutedEventArgs e) => ShowPreviews();

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ShowPreviews();
    }

    private void OnBackdropChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready) return;
        SizesBackdrop.Background = BackdropBox.SelectedIndex switch
        {
            1 => Brushes.White,
            2 => new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)),
            _ => (Brush)FindResource("Checkerboard"),
        };
    }

    // ----- Export -----

    private async void OnExport(object sender, RoutedEventArgs e)
    {
        if (_source is not { } source || !_previewCurrent) return;

        var options = ReadOptions(out var problem);
        if (options is null || Validate(options) is not null)
        {
            StatusText.Text = options is null ? problem : Validate(options) ?? "";
            return;
        }

        var dialog = new OpenFolderDialog { Title = "Choose where to save the icons" };
        if (dialog.ShowDialog(this) != true) return;
        var folder = dialog.FolderName;

        _exporting = true;
        ExportButton.IsEnabled = false;
        StatusText.Text = "Exporting...";
        try
        {
            var files = await Task.Run(() => IconSetExporter.Build(source, options));

            var existing = IconSetExporter.FindExisting(files, folder);
            if (existing.Count > 0)
            {
                var answer = MessageBox.Show(this,
                    $"{existing.Count} file(s) in this folder will be replaced, for example {existing[0]}.\n\nContinue?",
                    Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
                if (answer != MessageBoxResult.Yes)
                {
                    StatusText.Text = "Export cancelled.";
                    return;
                }
            }

            await Task.Run(() => IconSetExporter.Save(files, folder));
            StatusText.Text = $"Saved {files.Count} files to {folder}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "";
            MessageBox.Show(this, $"Export failed.\n\n{ex.Message}", Title,
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _exporting = false;
            ExportButton.IsEnabled = _previewCurrent;
        }
    }
}
