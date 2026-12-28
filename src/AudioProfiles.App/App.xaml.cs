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

        var provider = new WindowsCoreAudioStateProvider();
        var themeService = new ThemeService();
        var viewModel = new MainViewModel(
            provider,
            themeService,
            new WindowsCoreAudioController(),
            new JsonProfileStore(),
            new JsonHistoryStore(),
            new JsonUserPreferencesStore());

        _mainWindow = new MainWindow(viewModel)
        {
            DataContext = viewModel
        };
        _mainWindow.Show();
        _ = InitializeWindowAsync(viewModel, _mainWindow);
    }

    private static async Task InitializeWindowAsync(MainViewModel viewModel, MainWindow window)
    {
        await viewModel.InitializeAsync().ConfigureAwait(true);
        window.ConfigureHotkeys();
        window.ConfigureTray();
    }
}
