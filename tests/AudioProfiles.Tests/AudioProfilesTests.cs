using System.Text.Json;
using Tesselware.AudioProfiles.Application;
using Tesselware.AudioProfiles.Domain;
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

    [Fact]
    public async Task WritesDefaultVolumeAndSupportsUndo()
    {
        var controller = new FakeAudioController();
        var viewModel = CreateViewModel(controller, new AudioStateSnapshot
        {
            Source = "test",
            DefaultOutputDeviceId = "device",
            Devices = new[] { new AudioDeviceSnapshot { Id = "device", Name = "Headphones", IsDefault = true, VolumePercent = 50 } }
        });

        await viewModel.InitializeAsync();
        await viewModel.SetDefaultVolumeAsync(72);

        Assert.Equal(72, controller.DefaultVolume);
        Assert.True(viewModel.CanUndo);
        Assert.Single(viewModel.History);

        viewModel.UndoLastCommand.Execute(null);
        await WaitForAsync(() => !viewModel.IsWriting);
        Assert.Equal(50, controller.DefaultVolume);
    }

    [Fact]
    public async Task AppliesProfileAndRecordsSessionChanges()
    {
        var controller = new FakeAudioController();
        var profileStore = new InMemoryProfileStore();
        await profileStore.SaveAsync(new[]
        {
            new AudioProfileDefinition
            {
                Id = "music",
                Name = "Музыка",
                Rules = new[] { new AudioProfileRule { MatchType = "processName", MatchValue = "music", VolumePercent = 25 } }
            }
        });
        var viewModel = CreateViewModel(controller, new AudioStateSnapshot
        {
            Source = "test",
            DefaultOutputDeviceId = "device",
            Devices = new[] { new AudioDeviceSnapshot { Id = "device", Name = "Headphones", IsDefault = true, VolumePercent = 50 } },
            Sessions = new[] { new AudioSessionSnapshot { Id = "session", AppName = "Music", ProcessName = "music.exe", DeviceId = "device", ProcessId = 42, SessionIndex = 0, VolumePercent = 80, IsActive = true } }
        }, profileStore);

        await viewModel.InitializeAsync();
        var applied = await viewModel.ApplyProfileWithConfirmationAsync("music", _ => true);

        Assert.True(applied);
        Assert.Contains(controller.SessionVolumeChanges, item => item.Volume == 25);
        Assert.Contains(viewModel.History, entry => entry.Action.Contains("Музыка", StringComparison.Ordinal));
    }

    private static async Task<string> WriteSnapshotAsync(object snapshot)
    {
        var path = Path.Combine(Path.GetTempPath(), $"audioprofiles-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(snapshot));
        return path;
    }

    private static MainViewModel CreateViewModel(FakeAudioController controller, AudioStateSnapshot snapshot, IProfileStore? profileStore = null)
        => new(new FakeAudioStateProvider(snapshot), new ThemeService(), controller, profileStore, new InMemoryHistoryStore(), new InMemoryUserPreferencesStore());

    private static async Task WaitForAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 50 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition(), "The asynchronous operation did not complete in time.");
    }

    private sealed class FakeAudioStateProvider : IReadOnlyAudioStateProvider
    {
        private readonly AudioStateSnapshot _snapshot;
        public FakeAudioStateProvider(AudioStateSnapshot snapshot) => _snapshot = snapshot;
        public Task<AudioStateSnapshot> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(_snapshot);
    }

    private sealed class FakeAudioController : IAudioController
    {
        public int DefaultVolume { get; private set; }
        public List<(string SessionId, int Volume)> SessionVolumeChanges { get; } = new();
        public Task SetDefaultVolumeAsync(int volumePercent, CancellationToken cancellationToken = default)
        {
            DefaultVolume = volumePercent;
            return Task.CompletedTask;
        }
        public Task SetDefaultMuteAsync(bool muted, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SetSessionVolumeAsync(AudioSessionSnapshot session, int volumePercent, CancellationToken cancellationToken = default)
        {
            SessionVolumeChanges.Add((session.Id, volumePercent));
            return Task.CompletedTask;
        }
        public Task SetSessionMuteAsync(AudioSessionSnapshot session, bool muted, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
