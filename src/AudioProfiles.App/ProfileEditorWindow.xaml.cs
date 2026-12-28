using System.Windows;
using Tesselware.AudioProfiles.Domain;

namespace Tesselware.AudioProfiles;

public partial class ProfileEditorWindow : Window
{
    private readonly AudioProfileDefinition _profile;

    public ProfileEditorWindow(AudioProfileDefinition profile, Window owner)
    {
        InitializeComponent();
        Owner = owner;
        _profile = profile;
        NameBox.Text = profile.Name;
        DescriptionBox.Text = profile.Description;
        var firstRule = profile.Rules.FirstOrDefault();
        MatchBox.Text = firstRule?.MatchValue ?? string.Empty;
        VolumeSlider.Value = firstRule?.VolumePercent ?? 50;
        MuteBox.IsChecked = firstRule?.IsMuted ?? false;
    }

    public AudioProfileDefinition? Result { get; private set; }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        => VolumeLabel.Text = $"{(int)Math.Round(e.NewValue)}%";

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(MatchBox.Text))
        {
            System.Windows.MessageBox.Show(this, "Укажите название профиля и имя процесса.", "Проверьте поля", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var newRule = new AudioProfileRule
        {
            MatchType = "processName",
            MatchValue = MatchBox.Text.Trim(),
            VolumePercent = (int)Math.Round(VolumeSlider.Value),
            IsMuted = MuteBox.IsChecked == true
        };
        var rules = _profile.Rules.Where(rule => !rule.MatchValue.Equals(newRule.MatchValue, StringComparison.OrdinalIgnoreCase)).Append(newRule).ToArray();
        Result = _profile with
        {
            Name = NameBox.Text.Trim(),
            Description = DescriptionBox.Text.Trim(),
            Rules = rules,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
