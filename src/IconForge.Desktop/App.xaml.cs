using System.Windows;
using System.Windows.Threading;

namespace IconForge.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUnhandledException;
        base.OnStartup(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "IconForge", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = MainWindow is { IsLoaded: true };
    }
}
