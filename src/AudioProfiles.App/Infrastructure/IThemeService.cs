namespace Tesselware.AudioProfiles.Infrastructure;

public interface IThemeService
{
    string CurrentTheme { get; }
    event EventHandler? ThemeChanged;
    void ToggleTheme();
    void ApplyTheme(string theme);
}
