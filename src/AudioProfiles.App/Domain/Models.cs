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
    public int ProcessId { get; init; }
    public int SessionIndex { get; init; }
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

public sealed record AudioProfileDefinition
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Accent { get; init; } = "teal";
    public string TargetDeviceId { get; init; } = string.Empty;
    public bool IsEnabled { get; init; } = true;
    public IReadOnlyList<AudioProfileRule> Rules { get; init; } = Array.Empty<AudioProfileRule>();
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; init; } = DateTimeOffset.UtcNow;

    public AudioProfileSnapshot ToSnapshot()
        => new()
        {
            Id = Id,
            Name = Name,
            Description = Description,
            Accent = Accent,
            TargetDeviceId = TargetDeviceId,
            RuleCount = Rules.Count
        };
}

public sealed record AudioProfileRule
{
    public string MatchType { get; init; } = "processName";
    public string MatchValue { get; init; } = string.Empty;
    public int VolumePercent { get; init; }
    public bool IsMuted { get; init; }
    public bool IsEnabled { get; init; } = true;
}

public sealed record AudioChange
{
    public string TargetType { get; init; } = "endpoint";
    public string TargetId { get; init; } = string.Empty;
    public string TargetName { get; init; } = string.Empty;
    public int BeforeVolumePercent { get; init; }
    public int AfterVolumePercent { get; init; }
    public bool BeforeMuted { get; init; }
    public bool AfterMuted { get; init; }
}

public sealed record HistoryEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Action { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public bool IsUndo { get; init; }
    public IReadOnlyList<AudioChange> Changes { get; init; } = Array.Empty<AudioChange>();
}

public sealed record UserPreferences
{
    public string Theme { get; init; } = "light";
    public bool MinimizeToTray { get; init; } = true;
    public bool LaunchAtLogin { get; init; }
    public bool HotkeysEnabled { get; init; } = true;
    public bool ConfirmWrites { get; init; } = true;
    public string Language { get; init; } = "ru-RU";
}
