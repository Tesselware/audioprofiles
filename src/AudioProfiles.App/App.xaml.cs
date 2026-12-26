using System.IO;
using System.Windows;
using Tesselware.AudioProfiles.Application;
using Tesselware.AudioProfiles.Infrastructure;

namespace Tesselware.AudioProfiles;

public partial class App : System.Windows.Application
{
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var provider = new LocalSnapshotAudioStateProvider(
            Path.Combine(AppContext.BaseDirectory, "data", "audio-state.json"));
        var themeService = new ThemeService();
        var viewModel = new MainViewModel(provider, themeService);

        _mainWindow = new MainWindow(viewModel)
        {
            DataContext = viewModel
        };
        _mainWindow.Show();
        _ = viewModel.InitializeAsync();
    }
}
