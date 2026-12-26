using System.Collections.ObjectModel;

namespace Tesselware.AudioProfiles.Domain;

public sealed record AudioStateSnapshot
{
    public string SchemaVersion { get; init; } = "1.0";
    public string Source { get; init; } = "local-snapshot";
    public DateTimeOffset CapturedAt { get; init; } = DateTimeOffset.UtcNow;
    public string DefaultOutputDeviceId { get; init; } = string.Empty;
    public IReadOnlyList<AudioDeviceSnapshot> Devices { get; init; } = Array.Empty<AudioDeviceSnapshot>();
    public IReadOnlyList<AudioSessionSnapshot> Sessions { get; init; } = Array.Empty<AudioSessionSnapshot>();
    public IReadOnlyList<AudioProfileSnapshot> Profiles { get; init; } = Array.Empty<AudioProfileSnapshot>();
}

public sealed record AudioDeviceSnapshot
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Kind { get; init; } = "playback";
    public bool IsDefault { get; init; }
    public bool IsConnected { get; init; } = true;
    public int VolumePercent { get; init; }
    public bool IsMuted { get; init; }
}

public sealed record AudioSessionSnapshot
{
    public string Id { get; init; } = string.Empty;
    public string AppName { get; init; } = string.Empty;
    public string ProcessName { get; init; } = string.Empty;
    public string DeviceId { get; init; } = string.Empty;
    public int VolumePercent { get; init; }
    public bool IsMuted { get; init; }
    public bool IsActive { get; init; }
    public string ActivityLabel { get; init; } = string.Empty;
}

public sealed record AudioProfileSnapshot
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Accent { get; init; } = "teal";
    public string TargetDeviceId { get; init; } = string.Empty;
    public int RuleCount { get; init; }
}

public sealed record UserPreferences
{
    public string Theme { get; init; } = "light";
    public bool MinimizeToTray { get; init; } = true;
    public bool LaunchAtLogin { get; init; }
    public string Language { get; init; } = "ru-RU";
}
