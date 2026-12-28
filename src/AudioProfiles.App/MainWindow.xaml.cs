using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;
using Microsoft.Win32;
using Tesselware.AudioProfiles.Application;
using Tesselware.AudioProfiles.Infrastructure;

namespace Tesselware.AudioProfiles;

public partial class MainWindow : Window
{
    private GlobalHotkeyService? _hotkeyService;
    private TrayService? _trayService;
    private bool _exitRequested;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.PreferencesSaved += (_, _) =>
        {
            ConfigureHotkeys();
            ConfigureTray();
        };
    }

    public void ConfigureHotkeys()
    {
        if (DataContext is not MainViewModel viewModel) return;
        if (!viewModel.HotkeysEnabled)
        {
            _hotkeyService?.Dispose();
            _hotkeyService = null;
            return;
        }
        _hotkeyService?.Dispose();
        _hotkeyService = new GlobalHotkeyService(this, action =>
        {
            try
            {
                _ = action switch
                {
                    HotkeyAction.VolumeUp => viewModel.SetDefaultVolumeAsync(Math.Min(100, viewModel.DefaultDeviceVolume + 5)),
                    HotkeyAction.VolumeDown => viewModel.SetDefaultVolumeAsync(Math.Max(0, viewModel.DefaultDeviceVolume - 5)),
                    _ => viewModel.ToggleDefaultMuteAsync()
                };
            }
            catch (Exception exception)
            {
                viewModel.ErrorMessageForUi = exception.Message;
            }
        });
        _hotkeyService.Register();
    }

    public void ConfigureTray()
    {
        if (DataContext is not MainViewModel viewModel) return;
        if (!viewModel.MinimizeToTray)
        {
            _trayService?.Dispose();
            _trayService = null;
            return;
        }
        _trayService?.Dispose();
        _trayService = new TrayService(this, viewModel);
        _trayService.ExitRequested += (_, _) =>
        {
            _exitRequested = true;
            Close();
        };
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_exitRequested && DataContext is MainViewModel viewModel && viewModel.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _hotkeyService?.Dispose();
        _trayService?.Dispose();
        base.OnClosed(e);
    }

    private async void DefaultVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || sender is not Slider slider || DataContext is not MainViewModel viewModel)
        {
            return;
        }

        if (!slider.IsMouseCaptureWithin && Keyboard.FocusedElement != slider)
        {
            return;
        }

        try { await viewModel.SetDefaultVolumeAsync((int)Math.Round(e.NewValue)); }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }

    private async void ToggleMute_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;
        try { await viewModel.ToggleDefaultMuteAsync(); }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }

    private async void SessionVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || sender is not Slider slider || slider.Tag is not Tesselware.AudioProfiles.Domain.AudioSessionSnapshot session)
        {
            return;
        }

        if (!slider.IsMouseCaptureWithin && Keyboard.FocusedElement != slider)
        {
            return;
        }

        if (DataContext is not MainViewModel viewModel) return;
        try { await viewModel.SetSessionVolumeAsync(session, (int)Math.Round(e.NewValue)); }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }

    private async void SessionMute_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || (sender as System.Windows.Controls.Button)?.Tag is not Tesselware.AudioProfiles.Domain.AudioSessionSnapshot session) return;
        try { await viewModel.ToggleSessionMuteAsync(session); }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }

    private async void ApplyProfile_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || (sender as System.Windows.Controls.Button)?.Tag is not string profileId) return;
        try
        {
            await viewModel.ApplyProfileWithConfirmationAsync(
                profileId,
                prompt => System.Windows.MessageBox.Show(prompt, "Preview профиля", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes);
        }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }

    private async void NewProfile_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;
        var profile = new Tesselware.AudioProfiles.Domain.AudioProfileDefinition
        {
            Id = $"profile-{Guid.NewGuid():N}",
            Name = "Новый профиль",
            Description = "Пользовательский профиль"
        };
        var editor = new ProfileEditorWindow(profile, this);
        if (editor.ShowDialog() == true && editor.Result is not null)
        {
            await viewModel.SaveProfileAsync(editor.Result);
        }
    }

    private async void EditProfile_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || (sender as System.Windows.Controls.Button)?.Tag is not string profileId) return;
        var profile = viewModel.GetProfileDefinition(profileId);
        if (profile is null) return;
        var editor = new ProfileEditorWindow(profile, this);
        if (editor.ShowDialog() == true && editor.Result is not null)
        {
            await viewModel.SaveProfileAsync(editor.Result);
        }
    }

    private async void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || (sender as System.Windows.Controls.Button)?.Tag is not string profileId) return;
        var profile = viewModel.GetProfileDefinition(profileId);
        if (profile is null) return;
        if (System.Windows.MessageBox.Show(this, $"Удалить профиль «{profile.Name}»?", "Удаление профиля", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        await viewModel.DeleteProfileAsync(profileId);
    }

    private async void ExportProfiles_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "JSON profile bundle (*.json)|*.json", FileName = "Tesselware-AudioProfiles.json" };
        if (dialog.ShowDialog(this) != true) return;
        try { await viewModel.ExportProfilesAsync(dialog.FileName); }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }

    private async void ImportProfiles_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "JSON profile bundle (*.json)|*.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            if (System.Windows.MessageBox.Show(this, "Импорт объединит профили по идентификаторам и сохранит локальную копию. Продолжить?", "Импорт профилей", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            await viewModel.ImportProfilesAsync(dialog.FileName);
        }
        catch (Exception exception) { viewModel.ErrorMessageForUi = exception.Message; }
    }
}
