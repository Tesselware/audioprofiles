using System.Drawing;
using Forms = System.Windows.Forms;
using Tesselware.AudioProfiles;
using Tesselware.AudioProfiles.Application;

namespace Tesselware.AudioProfiles.Infrastructure;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly MainWindow _window;
    private readonly MainViewModel _viewModel;

    public event EventHandler? ExitRequested;

    public TrayService(MainWindow window, MainViewModel viewModel)
    {
        _window = window;
        _viewModel = viewModel;
        _icon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Tesselware AudioProfiles",
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };
        _icon.DoubleClick += (_, _) => ShowWindow();
    }

    public void ShowWindow()
    {
        _window.Show();
        _window.WindowState = System.Windows.WindowState.Normal;
        _window.Activate();
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Открыть AudioProfiles", null, (_, _) => ShowWindow());
        menu.Items.Add("Увеличить громкость", null, (_, _) => _ = _viewModel.SetDefaultVolumeAsync(Math.Min(100, _viewModel.DefaultDeviceVolume + 5)));
        menu.Items.Add("Уменьшить громкость", null, (_, _) => _ = _viewModel.SetDefaultVolumeAsync(Math.Max(0, _viewModel.DefaultDeviceVolume - 5)));
        menu.Items.Add("Переключить mute", null, (_, _) => _ = _viewModel.ToggleDefaultMuteAsync());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        return menu;
    }
}
