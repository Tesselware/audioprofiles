using System.Windows;

namespace Tesselware.AudioProfiles.Infrastructure;

public sealed class ThemeService : IThemeService
{
    public const string LightTheme = "light";
    public const string DarkTheme = "dark";

    public string CurrentTheme { get; private set; } = LightTheme;

    public event EventHandler? ThemeChanged;

    public void ToggleTheme() => ApplyTheme(CurrentTheme == LightTheme ? DarkTheme : LightTheme);

    public void ApplyTheme(string theme)
    {
        var normalizedTheme = string.Equals(theme, DarkTheme, StringComparison.OrdinalIgnoreCase)
            ? DarkTheme
            : LightTheme;

        if (CurrentTheme == normalizedTheme && System.Windows.Application.Current is null)
        {
            return;
        }

        CurrentTheme = normalizedTheme;

        if (System.Windows.Application.Current is not null)
        {
            var dictionary = new ResourceDictionary
            {
                Source = new Uri($"/Tesselware.AudioProfiles;component/Themes/{(CurrentTheme == DarkTheme ? "Dark" : "Light")}.xaml", UriKind.Relative)
            };
            System.Windows.Application.Current.Resources.MergedDictionaries.Clear();
            System.Windows.Application.Current.Resources.MergedDictionaries.Add(dictionary);
        }

        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }
}
