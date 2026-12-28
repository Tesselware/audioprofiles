using System.Windows;
using Tesselware.AudioProfiles.Application;

namespace Tesselware.AudioProfiles;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private async void DefaultVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || DataContext is not MainViewModel viewModel)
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
}
