using System.Text.Json;
using Tesselware.AudioProfiles.Application;
using Tesselware.AudioProfiles.Infrastructure;
using Xunit;

namespace Tesselware.AudioProfiles.Tests;

public sealed class AudioProfilesTests
{
    [Fact]
    public async Task ReadsValidSnapshot()
    {
        var path = await WriteSnapshotAsync(new
        {
            schemaVersion = "1.0",
            source = "test",
            capturedAt = DateTimeOffset.UtcNow,
            defaultOutputDeviceId = "headphones",
            devices = new[] { new { id = "headphones", name = "Headphones", kind = "playback", isDefault = true, isConnected = true, volumePercent = 61, isMuted = false } },
            sessions = Array.Empty<object>(),
            profiles = Array.Empty<object>()
        });

        try
        {
            var provider = new LocalSnapshotAudioStateProvider(path, TimeSpan.Zero);
            var snapshot = await provider.LoadAsync();
            Assert.Single(snapshot.Devices);
            Assert.Equal("Headphones", snapshot.Devices[0].Name);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task RejectsSnapshotWithoutDevices()
    {
        var path = await WriteSnapshotAsync(new
        {
            schemaVersion = "1.0",
            source = "test",
            capturedAt = DateTimeOffset.UtcNow,
            defaultOutputDeviceId = "",
            devices = Array.Empty<object>(),
            sessions = Array.Empty<object>(),
            profiles = Array.Empty<object>()
        });

        try
        {
            var provider = new LocalSnapshotAudioStateProvider(path, TimeSpan.Zero);
            var exception = await Assert.ThrowsAsync<AudioDataException>(() => provider.LoadAsync());
            Assert.Contains("аудиоустройств", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task RejectsMalformedJson()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audioprofiles-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, "{ this is not valid json }");

        try
        {
            var provider = new LocalSnapshotAudioStateProvider(path, TimeSpan.Zero);
            var exception = await Assert.ThrowsAsync<AudioDataException>(() => provider.LoadAsync());
            Assert.Contains("неверный формат", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task RefreshesViewModelAndNavigates()
    {
        var provider = new LocalSnapshotAudioStateProvider(
            Path.Combine(AppContext.BaseDirectory, "data", "audio-state.json"),
            TimeSpan.Zero);
        var viewModel = new MainViewModel(provider, new ThemeService());

        await viewModel.InitializeAsync();

        Assert.Equal(4, viewModel.Sessions.Count);
        Assert.Equal(3, viewModel.ActiveSessionsCount);
        Assert.Contains("Headphones", viewModel.DefaultDeviceName, StringComparison.OrdinalIgnoreCase);

        viewModel.NavigateProfilesCommand.Execute(null);
        Assert.True(viewModel.IsProfilesVisible);
    }

    [Fact]
    public void SwitchesThemeWithoutWpfApplication()
    {
        var themeService = new ThemeService();
        var viewModel = new MainViewModel(
            new LocalSnapshotAudioStateProvider("missing.json", TimeSpan.Zero),
            themeService);

        themeService.ApplyTheme(ThemeService.DarkTheme);

        Assert.True(viewModel.IsDarkTheme);
        Assert.Equal("Светлая тема", viewModel.ThemeButtonLabel);
    }

    private static async Task<string> WriteSnapshotAsync(object snapshot)
    {
        var path = Path.Combine(Path.GetTempPath(), $"audioprofiles-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(snapshot));
        return path;
    }
}
