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
}
